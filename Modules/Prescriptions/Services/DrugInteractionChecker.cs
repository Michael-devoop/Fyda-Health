using FaydaHealth.Prescriptions.Models;
using FaydaHealth.Prescriptions.DTOs;
using FaydaHealth.Prescriptions.Services;

namespace FaydaHealth.Prescriptions.Services;

/// <summary>
/// FR-410: warn about allergies and obvious drug interactions when prescribing.
/// ADVISORY ONLY — a warning never blocks care (the doctor sees it and decides).
/// The allergy half comes from Dev 3's API (IVisitApiClient.GetAllergiesAsync); the
/// drug-drug half is a small in-module rule set that a future AI service can replace —
/// everything behind one interface.
/// </summary>
public interface IDrugInteractionChecker
{
    Task<(List<PrescriptionWarningDto> Warnings, bool AllergyCheckAvailable, bool InteractionCheckAvailable)>
        CheckAsync(Guid patientId, IReadOnlyList<string> drugNames);
}

public class DrugInteractionChecker(IVisitApiClient visits) : IDrugInteractionChecker
{
    /// <summary>
    /// Cross-sensitivity aliases: an allergy to the KEY also covers the listed drugs.
    /// Heuristic support for FR-410, not a pharmacology database.
    /// </summary>
    private static readonly Dictionary<string, string[]> AllergyAliases = new(StringComparer.OrdinalIgnoreCase)
    {
        ["penicillin"] = ["amoxicillin", "ampicillin", "penicillin"],
        ["sulfa"] = ["sulfamethoxazole", "sulfadiazine", "cotrimoxazole"],
        ["aspirin"] = ["aspirin", "acetylsalicylic acid"]
    };

    /// <summary>
    /// Obvious pairwise interaction rules (demo set — extend or back with a DB table or
    /// AI service later; severity uses common convention: major/moderate/minor).
    /// </summary>
    private static readonly List<(string DrugA, string DrugB, string Severity, string Advice)> Rules =
    [
        ("warfarin", "amoxicillin", "major", "Antibiotics can potentiate warfarin — monitor INR closely."),
        ("warfarin", "ibuprofen", "major", "NSAIDs increase bleeding risk with anticoagulants — avoid."),
        ("warfarin", "aspirin", "major", "Combined anticoagulant + antiplatelet — high bleeding risk."),
        ("ibuprofen", "aspirin", "moderate", "NSAIDs can reduce aspirin's cardioprotective effect."),
        ("amoxicillin", "methotrexate", "moderate", "Penicillins can raise methotrexate toxicity."),
        ("ciprofloxacin", "theophylline", "moderate", "Quinolones raise theophylline levels."),
        ("metformin", "furosemide", "minor", "Furosemide may affect metformin clearance — monitor glucose.")
    ];

    public async Task<(List<PrescriptionWarningDto>, bool, bool)> CheckAsync(
        Guid patientId, IReadOnlyList<string> drugNames)
    {
        var warnings = new List<PrescriptionWarningDto>();

        // 1) Allergy half (Dev 3's API). Degrades gracefully — availability is reported, not thrown.
        var allergyLookup = await visits.GetAllergiesAsync(patientId);
        if (allergyLookup.Available)
        {
            foreach (var allergy in allergyLookup.Allergies)
            {
                foreach (var drug in drugNames)
                {
                    if (!AllergyMatches(allergy.Name, drug)) continue;
                    warnings.Add(new PrescriptionWarningDto(
                        "allergy",
                        allergy.Severity ?? "major",
                        drug,
                        null,
                        $"Patient has a documented allergy to '{allergy.Name}'" +
                        (string.IsNullOrWhiteSpace(allergy.Notes) ? "." : $": {allergy.Notes}")));
                }
            }
        }

        // 2) Drug-drug half (in-module rule set — always available).
        var names = drugNames
            .Where(n => !string.IsNullOrWhiteSpace(n))
            .Select(n => n.Trim())
            .ToList();

        for (var i = 0; i < names.Count; i++)
        {
            for (var j = i + 1; j < names.Count; j++)
            {
                foreach (var (a, b, severity, advice) in Rules)
                {
                    var hitForward = NamesMatch(names[i], a) && NamesMatch(names[j], b);
                    var hitReverse = NamesMatch(names[i], b) && NamesMatch(names[j], a);
                    if (!hitForward && !hitReverse) continue;

                    warnings.Add(new PrescriptionWarningDto(
                        "interaction", severity, names[i], names[j],
                        $"Possible {severity} interaction between {names[i]} and {names[j]} — {advice}"));
                }
            }
        }

        return (warnings, allergyLookup.Available, true);
    }

    private static bool NamesMatch(string prescribed, string rule) =>
        prescribed.Contains(rule, StringComparison.OrdinalIgnoreCase) ||
        rule.Contains(prescribed, StringComparison.OrdinalIgnoreCase);

    private static bool AllergyMatches(string allergy, string drug)
    {
        if (NamesMatch(allergy, drug)) return true;
        return AllergyAliases.TryGetValue(allergy, out var aliases) &&
               aliases.Any(alias => NamesMatch(alias, drug));
    }
}
