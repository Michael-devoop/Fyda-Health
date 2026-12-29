export type ApprovalCategory = 'Facility' | 'Staff'

export type ApprovalType =
  | 'hospital'
  | 'clinic'
  | 'pharmacy'
  | 'doctor'
  | 'nurse'
  | 'lab-technician'
  | 'pharmacist'

export type ApprovalRecommendation = 'approve' | 'reject' | 'none'

export type ApprovalStatus =
  | 'Pending'
  | 'Approved'
  | 'Rejected'
  | 'Info requested'

export type ApprovalDecision = 'approve' | 'reject' | 'request-info'

export interface ApprovalDocument {
  id: string
  title: string
  fileName: string
  kind: 'PDF' | 'Image'
  size: string
  issuer: string
  reference: string
  issuedAt: string
  expiresAt?: string
}

export interface ApprovalHistoryEntry {
  id: string
  at: string
  actor: string
  role: string
  decision: string
  note: string
}

export interface ApprovalItem {
  id: string
  category: ApprovalCategory
  name: string
  type: ApprovalType
  licenceNumber: string
  region: string
  city: string
  submittedAt: string
  recommendation: ApprovalRecommendation
  status: ApprovalStatus
  contactName: string
  contactPhone: string
  contactEmail: string
  address: string
  facility?: string
  specialty?: string
  documents: ApprovalDocument[]
  officerName: string
  officerRole: string
  officerNote: string
  decisionReason?: string
  history: ApprovalHistoryEntry[]
}

export const APPROVAL_TYPES: readonly ApprovalType[] = [
  'hospital',
  'clinic',
  'pharmacy',
  'doctor',
  'nurse',
  'lab-technician',
  'pharmacist',
]

export const APPROVAL_TYPE_LABELS: Record<ApprovalType, string> = {
  hospital: 'Hospital',
  clinic: 'Clinic',
  pharmacy: 'Pharmacy',
  doctor: 'Doctor',
  nurse: 'Nurse',
  'lab-technician': 'Lab technician',
  pharmacist: 'Pharmacist',
}

export const RECOMMENDATION_LABELS: Record<ApprovalRecommendation, string> = {
  approve: 'Recommend approve',
  reject: 'Recommend reject',
  none: 'No recommendation',
}

export const STATUS_LABELS: Record<ApprovalStatus, string> = {
  Pending: 'Pending verification',
  Approved: 'Approved',
  Rejected: 'Rejected',
  'Info requested': 'More information requested',
}

const FACILITY_TYPES: readonly ApprovalType[] = ['hospital', 'clinic', 'pharmacy']

export function isFacilityType(type: ApprovalType) {
  return FACILITY_TYPES.includes(type)
}

export const INITIAL_APPROVALS: ApprovalItem[] = [
  {
    id: 'apr-arsi-hospital',
    category: 'Facility',
    name: 'Arsi General Hospital',
    type: 'hospital',
    licenceNumber: 'FMH-2026-0184',
    region: 'Oromia',
    city: 'Asella',
    submittedAt: '2026-12-14T08:20:00Z',
    recommendation: 'approve',
    status: 'Pending',
    contactName: 'Dr. Bekele Girma',
    contactPhone: '+251 22 331 0148',
    contactEmail: 'administration@arsigeneral.example',
    address: 'Kebele 03, Asella, Oromia',
    facility: 'Arsi General Hospital',
    documents: [
      {
        id: 'doc-arsi-1',
        title: 'Business licence',
        fileName: 'arsi-business-licence-2026.pdf',
        kind: 'PDF',
        size: '1.2 MB',
        issuer: 'Oromia Trade and Industry Bureau',
        reference: 'OR-REG-2026-0184',
        issuedAt: '2026-01-16',
        expiresAt: '2029-01-15',
      },
      {
        id: 'doc-arsi-2',
        title: 'Facility registration certificate',
        fileName: 'arsi-facility-registration.pdf',
        kind: 'PDF',
        size: '860 KB',
        issuer: 'Oromia Regional Health Bureau',
        reference: 'OR-HB-FAC-2026-0412',
        issuedAt: '2026-02-03',
        expiresAt: '2028-02-02',
      },
      {
        id: 'doc-arsi-3',
        title: 'Premises inspection report',
        fileName: 'arsi-premises-inspection.pdf',
        kind: 'PDF',
        size: '2.4 MB',
        issuer: 'Asella Zonal Health Office',
        reference: 'OR-AZHO-INS-2026-119',
        issuedAt: '2026-12-09',
      },
    ],
    officerName: 'Alemayehu Desta',
    officerRole: 'Verification officer · Oromia',
    officerNote:
      'The regional health bureau confirmed the licence and the premises inspection passed on 9 December. No open corrective actions.',
    history: [
      {
        id: 'hist-arsi-1',
        at: '2026-12-14T09:05:00Z',
        actor: 'Alemayehu Desta',
        role: 'Verification officer',
        decision: 'Recommended approve',
        note: 'Desk review completed and documents matched the regional registry.',
      },
      {
        id: 'hist-arsi-2',
        at: '2024-06-12T10:30:00Z',
        actor: 'Tigist Haile',
        role: 'Senior verification officer',
        decision: 'Licence renewal approved',
        note: 'Previous facility licence renewal reviewed and approved for three years.',
      },
      {
        id: 'hist-arsi-3',
        at: '2019-04-02T08:45:00Z',
        actor: 'Mulugeta Assefa',
        role: 'Verification officer',
        decision: 'Initial registration approved',
        note: 'Hospital first registered on the national health record platform.',
      },
    ],
  },
  {
    id: 'apr-hana-tesfaye',
    category: 'Staff',
    name: 'Dr. Hana Tesfaye',
    type: 'doctor',
    licenceNumber: 'MD-2026-0451',
    region: 'Addis Ababa',
    city: 'Addis Ababa',
    submittedAt: '2026-12-14T11:10:00Z',
    recommendation: 'approve',
    status: 'Pending',
    contactName: 'Dr. Hana Tesfaye',
    contactPhone: '+251 91 144 0287',
    contactEmail: 'hana.tesfaye@healthmail.example',
    address: 'Kirkos Sub-city, Woreda 08, Addis Ababa',
    facility: 'Bole Community Clinic',
    specialty: 'Internal medicine',
    documents: [
      {
        id: 'doc-hana-1',
        title: 'Professional licence',
        fileName: 'hana-tesfaye-medical-licence.pdf',
        kind: 'PDF',
        size: '740 KB',
        issuer: 'Ethiopian Medical Council',
        reference: 'EMC-MD-2026-0451',
        issuedAt: '2026-03-11',
        expiresAt: '2029-03-10',
      },
      {
        id: 'doc-hana-2',
        title: 'Specialty certificate',
        fileName: 'hana-tesfaye-internal-medicine.pdf',
        kind: 'PDF',
        size: '1.1 MB',
        issuer: 'Addis Ababa University, College of Health Sciences',
        reference: 'AAU-IM-2025-2210',
        issuedAt: '2025-07-19',
      },
      {
        id: 'doc-hana-3',
        title: 'National ID card',
        fileName: 'hana-tesfaye-national-id.jpg',
        kind: 'Image',
        size: '420 KB',
        issuer: 'Ethiopian National ID Program',
        reference: 'ID-3078-****-2901',
        issuedAt: '2024-05-22',
        expiresAt: '2032-05-21',
      },
      {
        id: 'doc-hana-4',
        title: 'Good-standing letter',
        fileName: 'hana-tesfaye-good-standing.pdf',
        kind: 'PDF',
        size: '310 KB',
        issuer: 'Ethiopian Medical Council',
        reference: 'EMC-GS-2026-1187',
        issuedAt: '2026-12-02',
      },
    ],
    officerName: 'Selam Bekele',
    officerRole: 'Verification officer · Addis Ababa',
    officerNote:
      'Medical council licence and internal medicine specialty certificate verified. Good-standing letter dated 2 December 2026.',
    history: [
      {
        id: 'hist-hana-1',
        at: '2026-12-14T12:40:00Z',
        actor: 'Selam Bekele',
        role: 'Verification officer',
        decision: 'Recommended approve',
        note: 'Council register checked and employer letter confirmed.',
      },
      {
        id: 'hist-hana-2',
        at: '2025-02-18T09:20:00Z',
        actor: 'Yared Mekonnen',
        role: 'Verification officer',
        decision: 'Specialty registration approved',
        note: 'Internal medicine specialty recorded after certificate review.',
      },
    ],
  },
  {
    id: 'apr-meseret-alemu',
    category: 'Staff',
    name: 'Meseret Alemu',
    type: 'nurse',
    licenceNumber: 'RN-2026-0782',
    region: 'Amhara',
    city: 'Bahir Dar',
    submittedAt: '2026-12-15T09:30:00Z',
    recommendation: 'approve',
    status: 'Pending',
    contactName: 'Meseret Alemu',
    contactPhone: '+251 92 231 0455',
    contactEmail: 'meseret.alemu@healthmail.example',
    address: 'Belay Zeleke Road, Bahir Dar, Amhara',
    facility: 'Felege Hiwot Referral Hospital',
    specialty: 'Emergency nursing',
    documents: [
      {
        id: 'doc-meseret-1',
        title: 'Professional licence',
        fileName: 'meseret-alemu-nursing-licence.pdf',
        kind: 'PDF',
        size: '690 KB',
        issuer: 'Ethiopian Nurses and Midwives Council',
        reference: 'ENMC-RN-2026-0782',
        issuedAt: '2026-04-08',
        expiresAt: '2029-04-07',
      },
      {
        id: 'doc-meseret-2',
        title: 'Degree certificate',
        fileName: 'meseret-alemu-bsc-nursing.pdf',
        kind: 'PDF',
        size: '980 KB',
        issuer: 'Bahir Dar University',
        reference: 'BDU-NUR-2024-0881',
        issuedAt: '2024-07-12',
      },
      {
        id: 'doc-meseret-3',
        title: 'Facility sponsorship letter',
        fileName: 'meseret-alemu-sponsorship.pdf',
        kind: 'PDF',
        size: '280 KB',
        issuer: 'Felege Hiwot Referral Hospital',
        reference: 'FHRH-HR-2026-0455',
        issuedAt: '2026-12-01',
      },
    ],
    officerName: 'Tigist Haile',
    officerRole: 'Verification officer · Amhara',
    officerNote:
      'Nursing council registration confirmed. Facility sponsorship letter is attached and the emergency nursing rotation record is complete.',
    history: [
      {
        id: 'hist-meseret-1',
        at: '2026-12-15T10:15:00Z',
        actor: 'Tigist Haile',
        role: 'Verification officer',
        decision: 'Recommended approve',
        note: 'All council checks returned a match.',
      },
      {
        id: 'hist-meseret-2',
        at: '2024-09-05T08:50:00Z',
        actor: 'Mulugeta Assefa',
        role: 'Verification officer',
        decision: 'Initial licence reviewed',
        note: 'Graduate nurse licence recorded in the national register.',
      },
    ],
  },
  {
    id: 'apr-bole-clinic',
    category: 'Facility',
    name: 'Bole Community Clinic',
    type: 'clinic',
    licenceNumber: 'FMC-2026-0321',
    region: 'Addis Ababa',
    city: 'Addis Ababa',
    submittedAt: '2026-12-15T10:05:00Z',
    recommendation: 'approve',
    status: 'Pending',
    contactName: 'Dr. Solomon Girma',
    contactPhone: '+251 11 662 0177',
    contactEmail: 'manager@bolecommunity.example',
    address: 'Africa Avenue, Bole Sub-city, Addis Ababa',
    facility: 'Bole Community Clinic',
    documents: [
      {
        id: 'doc-bole-1',
        title: 'Business licence',
        fileName: 'bole-community-business-licence.pdf',
        kind: 'PDF',
        size: '1.0 MB',
        issuer: 'Addis Ababa Trade Bureau',
        reference: 'AA-REG-2026-0321',
        issuedAt: '2026-02-11',
        expiresAt: '2029-02-10',
      },
      {
        id: 'doc-bole-2',
        title: 'Facility registration certificate',
        fileName: 'bole-community-registration.pdf',
        kind: 'PDF',
        size: '790 KB',
        issuer: 'Addis Ababa Health Bureau',
        reference: 'AA-HB-FAC-2026-0321',
        issuedAt: '2026-03-04',
        expiresAt: '2028-03-03',
      },
      {
        id: 'doc-bole-3',
        title: 'Site visit checklist',
        fileName: 'bole-community-site-visit.pdf',
        kind: 'PDF',
        size: '1.6 MB',
        issuer: 'Bole Sub-city Health Office',
        reference: 'BOLE-HO-VIS-2026-054',
        issuedAt: '2026-12-04',
      },
    ],
    officerName: 'Selam Bekele',
    officerRole: 'Verification officer · Addis Ababa',
    officerNote:
      'All documents match the commercial register. The clinic address was confirmed during a site visit on 4 December.',
    history: [
      {
        id: 'hist-bole-1',
        at: '2026-12-15T11:00:00Z',
        actor: 'Selam Bekele',
        role: 'Verification officer',
        decision: 'Recommended approve',
        note: 'Commercial register and health bureau records both verified.',
      },
      {
        id: 'hist-bole-2',
        at: '2023-08-21T13:10:00Z',
        actor: 'Alemayehu Desta',
        role: 'Verification officer',
        decision: 'Annual renewal approved',
        note: 'Clinic renewal completed after a routine documentation check.',
      },
    ],
  },
  {
    id: 'apr-gondar-pharmacy',
    category: 'Facility',
    name: 'Gondar Hills Pharmacy',
    type: 'pharmacy',
    licenceNumber: 'FPH-2026-0227',
    region: 'Amhara',
    city: 'Gondar',
    submittedAt: '2026-12-15T14:40:00Z',
    recommendation: 'reject',
    status: 'Pending',
    contactName: 'Fikremariam Ayele',
    contactPhone: '+251 58 112 0290',
    contactEmail: 'owner@gondarhills.example',
    address: 'Arada Sub-city, Gondar, Amhara',
    facility: 'Gondar Hills Pharmacy',
    documents: [
      {
        id: 'doc-gondar-1',
        title: 'Business licence',
        fileName: 'gondar-hills-business-licence.pdf',
        kind: 'PDF',
        size: '940 KB',
        issuer: 'Amhara Trade Bureau',
        reference: 'AM-REG-2026-0227',
        issuedAt: '2023-01-09',
        expiresAt: '2026-01-08',
      },
      {
        id: 'doc-gondar-2',
        title: 'Pharmacy registration certificate',
        fileName: 'gondar-hills-registration.pdf',
        kind: 'PDF',
        size: '610 KB',
        issuer: 'Amhara Health Bureau',
        reference: 'AM-HB-PHA-2023-0227',
        issuedAt: '2023-02-14',
        expiresAt: '2026-11-30',
      },
      {
        id: 'doc-gondar-3',
        title: 'Pharmacist-in-charge licence',
        fileName: 'gondar-hills-pic-licence.pdf',
        kind: 'PDF',
        size: '520 KB',
        issuer: 'Ethiopian Pharmacy Council',
        reference: 'EPC-PH-2025-0918',
        issuedAt: '2025-05-06',
        expiresAt: '2028-05-05',
      },
    ],
    officerName: 'Tigist Haile',
    officerRole: 'Verification officer · Amhara',
    officerNote:
      'The facility registration certificate expired on 30 November 2026 and the renewal receipt is not attached. Recommend rejection until a valid certificate is provided.',
    history: [
      {
        id: 'hist-gondar-1',
        at: '2026-12-16T08:25:00Z',
        actor: 'Tigist Haile',
        role: 'Verification officer',
        decision: 'Recommended reject',
        note: 'Expired health bureau certificate; renewal evidence requested but not received.',
      },
      {
        id: 'hist-gondar-2',
        at: '2026-05-30T11:45:00Z',
        actor: 'Mulugeta Assefa',
        role: 'Verification officer',
        decision: 'Documents requested',
        note: 'Asked the applicant to upload an updated registration certificate.',
      },
      {
        id: 'hist-gondar-3',
        at: '2023-03-02T09:15:00Z',
        actor: 'Alemayehu Desta',
        role: 'Verification officer',
        decision: 'Initial registration approved',
        note: 'Pharmacy first registered after a successful premises inspection.',
      },
    ],
  },
  {
    id: 'apr-hawassa-clinic',
    category: 'Facility',
    name: 'Hawassa Bay Diagnostic Clinic',
    type: 'clinic',
    licenceNumber: 'FMC-2026-0308',
    region: 'Sidama',
    city: 'Hawassa',
    submittedAt: '2026-12-16T09:15:00Z',
    recommendation: 'none',
    status: 'Pending',
    contactName: 'Dr. Selamawit Abebe',
    contactPhone: '+251 46 220 0322',
    contactEmail: 'frontdesk@hawassabay.example',
    address: 'Lakefront Road, Hawassa, Sidama',
    facility: 'Hawassa Bay Diagnostic Clinic',
    documents: [
      {
        id: 'doc-hawassa-1',
        title: 'Business licence',
        fileName: 'hawassa-bay-business-licence.pdf',
        kind: 'PDF',
        size: '1.1 MB',
        issuer: 'Sidama Trade Bureau',
        reference: 'SD-REG-2026-0308',
        issuedAt: '2026-03-19',
        expiresAt: '2029-03-18',
      },
      {
        id: 'doc-hawassa-2',
        title: 'Facility registration certificate',
        fileName: 'hawassa-bay-registration.pdf',
        kind: 'PDF',
        size: '770 KB',
        issuer: 'Sidama Regional Health Bureau',
        reference: 'SD-HB-FAC-2026-0308',
        issuedAt: '2026-04-02',
        expiresAt: '2028-04-01',
      },
      {
        id: 'doc-hawassa-3',
        title: 'Equipment list',
        fileName: 'hawassa-bay-equipment-list.pdf',
        kind: 'PDF',
        size: '340 KB',
        issuer: 'Hawassa Bay Diagnostic Clinic',
        reference: 'HB-EQ-2026-012',
        issuedAt: '2026-12-08',
      },
    ],
    officerName: 'Beza Lemma',
    officerRole: 'Verification officer · Sidama',
    officerNote:
      'Awaiting confirmation of the diagnostic equipment list from the regional bureau before a recommendation can be made.',
    history: [
      {
        id: 'hist-hawassa-1',
        at: '2026-12-16T10:05:00Z',
        actor: 'Beza Lemma',
        role: 'Verification officer',
        decision: 'Review opened',
        note: 'Initial desk check started; equipment list sent to the regional bureau for confirmation.',
      },
      {
        id: 'hist-hawassa-2',
        at: '2025-11-11T14:20:00Z',
        actor: 'Selam Bekele',
        role: 'Verification officer',
        decision: 'Inspection completed',
        note: 'Previous annual inspection found no major issues.',
      },
    ],
  },
  {
    id: 'apr-yonas-kebede',
    category: 'Staff',
    name: 'Yonas Kebede',
    type: 'lab-technician',
    licenceNumber: 'LT-2026-0517',
    region: 'Sidama',
    city: 'Hawassa',
    submittedAt: '2026-12-16T13:20:00Z',
    recommendation: 'reject',
    status: 'Pending',
    contactName: 'Yonas Kebede',
    contactPhone: '+251 91 672 0490',
    contactEmail: 'yonas.kebede@healthmail.example',
    address: 'Tabor Sub-city, Hawassa, Sidama',
    facility: 'Hawassa Bay Diagnostic Clinic',
    specialty: 'Medical laboratory science',
    documents: [
      {
        id: 'doc-yonas-1',
        title: 'Professional licence',
        fileName: 'yonas-kebede-lab-licence.pdf',
        kind: 'PDF',
        size: '660 KB',
        issuer: 'Ethiopian Medical Laboratory Association',
        reference: 'EMLA-LT-2026-0517',
        issuedAt: '2026-01-28',
        expiresAt: '2029-01-27',
      },
      {
        id: 'doc-yonas-2',
        title: 'Degree certificate',
        fileName: 'yonas-kebede-bsc-lab.pdf',
        kind: 'PDF',
        size: '890 KB',
        issuer: 'Hawassa University',
        reference: 'HU-LAB-2023-0442',
        issuedAt: '2023-07-15',
      },
      {
        id: 'doc-yonas-3',
        title: 'National ID card',
        fileName: 'yonas-kebede-national-id.jpg',
        kind: 'Image',
        size: '390 KB',
        issuer: 'Ethiopian National ID Program',
        reference: 'ID-6250-****-7341',
        issuedAt: '2024-02-09',
        expiresAt: '2032-02-08',
      },
    ],
    officerName: 'Beza Lemma',
    officerRole: 'Verification officer · Sidama',
    officerNote:
      'The laboratory technician certificate could not be verified with the regional council; the uploaded copy is not certified.',
    history: [
      {
        id: 'hist-yonas-1',
        at: '2026-12-16T14:30:00Z',
        actor: 'Beza Lemma',
        role: 'Verification officer',
        decision: 'Recommended reject',
        note: 'Council could not confirm the licence; uncertified copy was uploaded.',
      },
      {
        id: 'hist-yonas-2',
        at: '2026-03-04T10:00:00Z',
        actor: 'Tigist Haile',
        role: 'Verification officer',
        decision: 'Documents requested',
        note: 'Requested a certified copy of the degree certificate.',
      },
    ],
  },
  {
    id: 'apr-mekelle-hospital',
    category: 'Facility',
    name: 'Mekelle Kidney Hospital',
    type: 'hospital',
    licenceNumber: 'FMH-2026-0191',
    region: 'Tigray',
    city: 'Mekelle',
    submittedAt: '2026-12-17T11:30:00Z',
    recommendation: 'approve',
    status: 'Pending',
    contactName: 'Dr. Gebremedhin Hagos',
    contactPhone: '+251 34 440 0261',
    contactEmail: 'admin@mekellekidney.example',
    address: 'Hadnet Sub-city, Mekelle, Tigray',
    facility: 'Mekelle Kidney Hospital',
    documents: [
      {
        id: 'doc-mekelle-1',
        title: 'Business licence',
        fileName: 'mekelle-kidney-business-licence.pdf',
        kind: 'PDF',
        size: '1.3 MB',
        issuer: 'Tigray Trade Bureau',
        reference: 'TG-REG-2026-0191',
        issuedAt: '2026-01-22',
        expiresAt: '2029-01-21',
      },
      {
        id: 'doc-mekelle-2',
        title: 'Facility registration certificate',
        fileName: 'mekelle-kidney-registration.pdf',
        kind: 'PDF',
        size: '810 KB',
        issuer: 'Tigray Regional Health Bureau',
        reference: 'TG-HB-FAC-2026-0191',
        issuedAt: '2026-02-17',
        expiresAt: '2028-02-16',
      },
      {
        id: 'doc-mekelle-3',
        title: 'Fire-safety certificate',
        fileName: 'mekelle-kidney-fire-safety.pdf',
        kind: 'PDF',
        size: '450 KB',
        issuer: 'Tigray Fire and Rescue Commission',
        reference: 'TG-FR-2026-0339',
        issuedAt: '2026-08-14',
        expiresAt: '2027-08-13',
      },
      {
        id: 'doc-mekelle-4',
        title: 'Leadership list',
        fileName: 'mekelle-kidney-leadership.xlsx.pdf',
        kind: 'PDF',
        size: '260 KB',
        issuer: 'Mekelle Kidney Hospital',
        reference: 'MKH-LEAD-2026-006',
        issuedAt: '2026-12-01',
      },
    ],
    officerName: 'Haftom Berhe',
    officerRole: 'Verification officer · Tigray',
    officerNote:
      'Hospital registration and leadership list are complete. Fire-safety certificate is valid through August 2027.',
    history: [
      {
        id: 'hist-mekelle-1',
        at: '2026-12-17T12:20:00Z',
        actor: 'Haftom Berhe',
        role: 'Verification officer',
        decision: 'Recommended approve',
        note: 'All four documents matched the regional registry.',
      },
      {
        id: 'hist-mekelle-2',
        at: '2024-10-07T09:40:00Z',
        actor: 'Alemayehu Desta',
        role: 'Senior verification officer',
        decision: 'Licence renewal approved',
        note: 'Renewal approved after a completed fire-safety review.',
      },
    ],
  },
  {
    id: 'apr-meron-bekele',
    category: 'Staff',
    name: 'Meron Bekele',
    type: 'pharmacist',
    licenceNumber: 'PH-2026-0644',
    region: 'Addis Ababa',
    city: 'Addis Ababa',
    submittedAt: '2026-12-17T10:15:00Z',
    recommendation: 'none',
    status: 'Pending',
    contactName: 'Meron Bekele',
    contactPhone: '+251 91 882 0356',
    contactEmail: 'meron.bekele@healthmail.example',
    address: 'Lideta Sub-city, Woreda 07, Addis Ababa',
    facility: 'Bole Community Clinic',
    specialty: 'Clinical pharmacy',
    documents: [
      {
        id: 'doc-meron-1',
        title: 'Professional licence',
        fileName: 'meron-bekele-pharmacy-licence.pdf',
        kind: 'PDF',
        size: '700 KB',
        issuer: 'Ethiopian Pharmacy Council',
        reference: 'EPC-PH-2026-0644',
        issuedAt: '2026-02-24',
        expiresAt: '2029-02-23',
      },
      {
        id: 'doc-meron-2',
        title: 'Degree certificate',
        fileName: 'meron-bekele-pharmd.pdf',
        kind: 'PDF',
        size: '1.0 MB',
        issuer: 'Addis Ababa University',
        reference: 'AAU-PHM-2022-0917',
        issuedAt: '2022-07-09',
      },
      {
        id: 'doc-meron-3',
        title: 'National ID card',
        fileName: 'meron-bekele-national-id.jpg',
        kind: 'Image',
        size: '405 KB',
        issuer: 'Ethiopian National ID Program',
        reference: 'ID-3078-****-5520',
        issuedAt: '2023-10-18',
        expiresAt: '2031-10-17',
      },
    ],
    officerName: 'Selam Bekele',
    officerRole: 'Verification officer · Addis Ababa',
    officerNote:
      "Awaiting the pharmacy council's confirmation of the licence number before completing the review.",
    history: [
      {
        id: 'hist-meron-1',
        at: '2026-12-17T11:05:00Z',
        actor: 'Selam Bekele',
        role: 'Verification officer',
        decision: 'Review opened',
        note: 'Licence number sent to the pharmacy council for confirmation.',
      },
      {
        id: 'hist-meron-2',
        at: '2024-12-03T13:15:00Z',
        actor: 'Yared Mekonnen',
        role: 'Verification officer',
        decision: 'Registration renewed',
        note: 'Annual practising registration renewed after document check.',
      },
    ],
  },
  {
    id: 'apr-dire-dawa-pharmacy',
    category: 'Facility',
    name: 'Dire Dawa Care Pharmacy',
    type: 'pharmacy',
    licenceNumber: 'FPH-2026-0233',
    region: 'Dire Dawa',
    city: 'Dire Dawa',
    submittedAt: '2026-12-18T08:45:00Z',
    recommendation: 'approve',
    status: 'Pending',
    contactName: 'Nuria Mohammed',
    contactPhone: '+251 25 111 0384',
    contactEmail: 'owner@diredawacare.example',
    address: 'Kebele 02, Dire Dawa',
    facility: 'Dire Dawa Care Pharmacy',
    documents: [
      {
        id: 'doc-dire-1',
        title: 'Business licence',
        fileName: 'dire-dawa-care-business-licence.pdf',
        kind: 'PDF',
        size: '980 KB',
        issuer: 'Dire Dawa Trade Bureau',
        reference: 'DD-REG-2026-0233',
        issuedAt: '2026-02-27',
        expiresAt: '2029-02-26',
      },
      {
        id: 'doc-dire-2',
        title: 'Pharmacy registration certificate',
        fileName: 'dire-dawa-care-registration.pdf',
        kind: 'PDF',
        size: '640 KB',
        issuer: 'Dire Dawa Health Bureau',
        reference: 'DD-HB-PHA-2026-0233',
        issuedAt: '2026-03-12',
        expiresAt: '2028-03-11',
      },
      {
        id: 'doc-dire-3',
        title: 'Pharmacist-in-charge licence',
        fileName: 'dire-dawa-care-pic-licence.pdf',
        kind: 'PDF',
        size: '510 KB',
        issuer: 'Ethiopian Pharmacy Council',
        reference: 'EPC-PH-2025-0744',
        issuedAt: '2025-06-20',
        expiresAt: '2028-06-19',
      },
    ],
    officerName: 'Fatuma Ali',
    officerRole: 'Verification officer · Dire Dawa',
    officerNote:
      'Ownership documents and pharmacist-in-charge licence verified. Ready for approval.',
    history: [
      {
        id: 'hist-dire-1',
        at: '2026-12-18T09:30:00Z',
        actor: 'Fatuma Ali',
        role: 'Verification officer',
        decision: 'Recommended approve',
        note: 'All documents checked against the trade and health registries.',
      },
      {
        id: 'hist-dire-2',
        at: '2025-09-15T10:50:00Z',
        actor: 'Beza Lemma',
        role: 'Verification officer',
        decision: 'Ownership change approved',
        note: 'Transfer of ownership recorded with supporting sale agreement.',
      },
    ],
  },
  {
    id: 'apr-dawit-tadesse',
    category: 'Staff',
    name: 'Dr. Dawit Tadesse',
    type: 'doctor',
    licenceNumber: 'MD-2026-0474',
    region: 'Tigray',
    city: 'Mekelle',
    submittedAt: '2026-12-18T15:00:00Z',
    recommendation: 'approve',
    status: 'Pending',
    contactName: 'Dr. Dawit Tadesse',
    contactPhone: '+251 91 455 0718',
    contactEmail: 'dawit.tadesse@healthmail.example',
    address: 'Ayder Sub-city, Mekelle, Tigray',
    facility: 'Mekelle Kidney Hospital',
    specialty: 'Orthopaedic surgery',
    documents: [
      {
        id: 'doc-dawit-1',
        title: 'Professional licence',
        fileName: 'dawit-tadesse-medical-licence.pdf',
        kind: 'PDF',
        size: '730 KB',
        issuer: 'Ethiopian Medical Council',
        reference: 'EMC-MD-2026-0474',
        issuedAt: '2026-03-30',
        expiresAt: '2029-03-29',
      },
      {
        id: 'doc-dawit-2',
        title: 'Specialty certificate',
        fileName: 'dawit-tadesse-orthopaedics.pdf',
        kind: 'PDF',
        size: '1.2 MB',
        issuer: 'Mekelle University, College of Health Sciences',
        reference: 'MU-ORT-2025-0318',
        issuedAt: '2025-08-22',
      },
      {
        id: 'doc-dawit-3',
        title: 'Good-standing letter',
        fileName: 'dawit-tadesse-good-standing.pdf',
        kind: 'PDF',
        size: '320 KB',
        issuer: 'Ethiopian Medical Council',
        reference: 'EMC-GS-2026-1240',
        issuedAt: '2026-12-05',
      },
    ],
    officerName: 'Haftom Berhe',
    officerRole: 'Verification officer · Tigray',
    officerNote:
      'Orthopaedic specialty certificate and council licence verified. No disciplinary record found.',
    history: [
      {
        id: 'hist-dawit-1',
        at: '2026-12-18T16:05:00Z',
        actor: 'Haftom Berhe',
        role: 'Verification officer',
        decision: 'Recommended approve',
        note: 'Medical council register checked; no open restrictions.',
      },
      {
        id: 'hist-dawit-2',
        at: '2024-04-09T11:25:00Z',
        actor: 'Tigist Haile',
        role: 'Verification officer',
        decision: 'Facility credentialing approved',
        note: 'Approved for inpatient orthopaedic care at Mekelle Kidney Hospital.',
      },
    ],
  },
  {
    id: 'apr-jimma-clinic',
    category: 'Facility',
    name: 'Jimma Family Clinic',
    type: 'clinic',
    licenceNumber: 'FMC-2026-0330',
    region: 'Oromia',
    city: 'Jimma',
    submittedAt: '2026-12-19T09:00:00Z',
    recommendation: 'none',
    status: 'Pending',
    contactName: 'Dr. Kemal Worku',
    contactPhone: '+251 47 111 0283',
    contactEmail: 'clinic@jimmafamily.example',
    address: 'Kebele 05, Jimma, Oromia',
    facility: 'Jimma Family Clinic',
    documents: [
      {
        id: 'doc-jimma-1',
        title: 'Business licence',
        fileName: 'jimma-family-business-licence.pdf',
        kind: 'PDF',
        size: '1.0 MB',
        issuer: 'Oromia Trade Bureau',
        reference: 'OR-REG-2026-0330',
        issuedAt: '2026-04-01',
        expiresAt: '2029-03-31',
      },
      {
        id: 'doc-jimma-2',
        title: 'Facility registration certificate',
        fileName: 'jimma-family-registration.pdf',
        kind: 'PDF',
        size: '720 KB',
        issuer: 'Oromia Regional Health Bureau',
        reference: 'OR-HB-FAC-2026-0330',
        issuedAt: '2026-04-19',
        expiresAt: '2028-04-18',
      },
      {
        id: 'doc-jimma-3',
        title: 'Owner ID card',
        fileName: 'jimma-family-owner-id.jpg',
        kind: 'Image',
        size: '380 KB',
        issuer: 'Ethiopian National ID Program',
        reference: 'ID-6250-****-1194',
        issuedAt: '2024-08-12',
        expiresAt: '2032-08-11',
      },
    ],
    officerName: 'Alemayehu Desta',
    officerRole: 'Verification officer · Oromia',
    officerNote:
      'New application received on 19 December. Officer has not yet completed the desk review.',
    history: [
      {
        id: 'hist-jimma-1',
        at: '2026-12-19T09:45:00Z',
        actor: 'Alemayehu Desta',
        role: 'Verification officer',
        decision: 'Application received',
        note: 'Documents accepted into the verification queue.',
      },
      {
        id: 'hist-jimma-2',
        at: '2025-06-24T12:15:00Z',
        actor: 'Mulugeta Assefa',
        role: 'Verification officer',
        decision: 'Name change approved',
        note: 'Facility trading name updated in the national register.',
      },
    ],
  },
]

export interface ApprovalFilters {
  tab?: 'all' | ApprovalCategory
  query?: string
  type?: ApprovalType | 'all'
  region?: string | 'all'
  submittedDate?: string
}

export function sortOldestFirst(items: ApprovalItem[]) {
  return [...items].sort(
    (left, right) =>
      new Date(left.submittedAt).getTime() - new Date(right.submittedAt).getTime(),
  )
}

export function approvalRegions(items: ApprovalItem[]) {
  return Array.from(new Set(items.map((item) => item.region))).sort((a, b) =>
    a.localeCompare(b),
  )
}

export function filterApprovals(
  items: ApprovalItem[],
  filters: ApprovalFilters = {},
) {
  const tab = filters.tab ?? 'all'
  const type = filters.type ?? 'all'
  const region = filters.region ?? 'all'
  const submittedDate = filters.submittedDate?.trim() ?? ''
  const needle = filters.query?.trim().toLowerCase() ?? ''

  return sortOldestFirst(items).filter((item) => {
    if (tab !== 'all' && item.category !== tab) return false
    if (type !== 'all' && item.type !== type) return false
    if (region !== 'all' && item.region !== region) return false
    if (submittedDate && item.submittedAt.slice(0, 10) !== submittedDate) {
      return false
    }
    if (!needle) return true
    return [
      item.name,
      item.licenceNumber,
      item.region,
      item.city,
      APPROVAL_TYPE_LABELS[item.type],
      item.facility ?? '',
    ].some((value) => value.toLowerCase().includes(needle))
  })
}

export function countApprovals(items: ApprovalItem[]) {
  return {
    all: items.length,
    facilities: items.filter((item) => item.category === 'Facility').length,
    staff: items.filter((item) => item.category === 'Staff').length,
  }
}

export function pendingCount(items: ApprovalItem[]) {
  return items.filter((item) => item.status === 'Pending').length
}

export function waitingDays(submittedAt: string, asOf: Date = new Date()) {
  const diff = asOf.getTime() - new Date(submittedAt).getTime()
  return Math.max(0, Math.floor(diff / 86_400_000))
}

export function waitingLabel(submittedAt: string, asOf: Date = new Date()) {
  const days = waitingDays(submittedAt, asOf)
  if (days === 0) return 'waiting since today'
  return `waiting ${days} ${days === 1 ? 'day' : 'days'}`
}

export function formatShortDate(iso: string) {
  return new Intl.DateTimeFormat('en-GB', {
    day: 'numeric',
    month: 'short',
    year: 'numeric',
    timeZone: 'UTC',
  }).format(new Date(iso))
}

export function formatDecisionDate(iso: string) {
  return new Intl.DateTimeFormat('en-GB', {
    day: 'numeric',
    month: 'short',
    year: 'numeric',
    hour: '2-digit',
    minute: '2-digit',
    hour12: false,
    timeZone: 'UTC',
  }).format(new Date(iso))
}

export function applyApprovalDecision(
  items: ApprovalItem[],
  id: string,
  decision: ApprovalDecision,
  options: { reason?: string; at?: string; actor?: string } = {},
) {
  const reason = options.reason?.trim() ?? ''
  if ((decision === 'reject' || decision === 'request-info') && !reason) {
    return items
  }
  const at = options.at ?? new Date().toISOString()
  const actor = options.actor ?? 'Selamawit Tadesse'
  if (!items.some((item) => item.id === id)) return items

  return items.map((item) => {
    if (item.id !== id) return item
    if (decision === 'approve') {
      return {
        ...item,
        status: 'Approved' as const,
        decisionReason: undefined,
        history: [
          {
            id: `${item.id}-decision-${at}`,
            at,
            actor,
            role: 'System administrator',
            decision: 'Approved',
            note: 'Verification approved and the applicant was notified.',
          },
          ...item.history,
        ],
      }
    }
    if (decision === 'reject') {
      return {
        ...item,
        status: 'Rejected' as const,
        decisionReason: reason,
        history: [
          {
            id: `${item.id}-decision-${at}`,
            at,
            actor,
            role: 'System administrator',
            decision: 'Rejected',
            note: reason,
          },
          ...item.history,
        ],
      }
    }
    return {
      ...item,
      status: 'Info requested' as const,
      decisionReason: reason,
      history: [
        {
          id: `${item.id}-decision-${at}`,
          at,
          actor,
          role: 'System administrator',
          decision: 'More information requested',
          note: reason,
        },
        ...item.history,
      ],
    }
  })
}
