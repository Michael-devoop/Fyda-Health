using FaydaHealth.Pharmacy.DTOs;
using FaydaHealth.Pharmacy.Services;
using Microsoft.Extensions.Logging;

namespace FaydaHealth.Prescriptions.Services;

public sealed class InProcessDrugApiClient(
    IDrugCatalogService catalog,
    ILogger<InProcessDrugApiClient> logger) : IDrugApiClient
{
    public async Task<DrugSnapshot?> GetDrugAsync(Guid drugId)
    {
        try
        {
            var drug = await catalog.GetDrugAsync(drugId);
            return new DrugSnapshot(
                drug.Id,
                drug.Name,
                drug.Strength,
                drug.Form,
                drug.AtcCode,
                drug.Status,
                drug.PriceEtb,
                drug.StockQuantity,
                drug.LowStockThreshold,
                drug.IsLowStock,
                drug.RefillLimit,
                drug.MaxQuantityPerLine,
                drug.Version);
        }
        catch (FaydaHealth.Pharmacy.Services.NotFoundException)
        {
            return null;
        }
        catch (FaydaHealth.Pharmacy.Services.AppException ex)
        {
            throw Map(ex);
        }
    }

    public async Task<StockResult> IssueStockAsync(Guid drugId, int quantity, string? reason)
    {
        try
        {
            var result = await catalog.IssueStockAsync(
                drugId, new StockIssueRequest(quantity, reason));
            return new StockResult(result.DrugId, result.RemainingStock, result.IsLowStock);
        }
        catch (FaydaHealth.Pharmacy.Services.NotFoundException)
        {
            throw new NotFoundException("Drug");
        }
        catch (FaydaHealth.Pharmacy.Services.AppException ex)
        {
            throw Map(ex);
        }
    }

    public async Task ReleaseStockAsync(Guid drugId, int quantity, string? reason)
    {
        try
        {
            await catalog.ReleaseStockAsync(drugId, new StockReleaseRequest(quantity, reason));
        }
        catch (Exception ex)
        {
            logger.LogError(ex,
                "STOCK DRIFT RISK — could not release {Quantity} unit(s) of drug {DrugId} back to the pharmacy module",
                quantity, drugId);
        }
    }

    private static Exception Map(FaydaHealth.Pharmacy.Services.AppException ex) => ex switch
    {
        FaydaHealth.Pharmacy.Services.NotFoundException => new NotFoundException("Drug"),
        FaydaHealth.Pharmacy.Services.ForbiddenError => new ForbiddenError(ex.Message),
        FaydaHealth.Pharmacy.Services.BadRequestError => new BadRequestError(ex.Message),
        FaydaHealth.Pharmacy.Services.ConflictError => new ConflictError(ex.Message),
        _ => new ConflictError(ex.Message)
    };
}
