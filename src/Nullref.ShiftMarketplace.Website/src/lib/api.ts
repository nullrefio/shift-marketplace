/**
 * Wire types come from the committed contract: `openapi.json` (written by `ApiSpecTest`) -> `npm run api:types` ->
 * `api-schema.d.ts` (standards.md section 26). Never edit the schema file and never write a wire type by hand: a field renamed or
 * retyped in the API becomes a compile error here. Local date-times on the wire are the shift's own wall-clock time
 * (`2026-10-20T07:00:00`); `timeZoneId` says which zone.
 */
import type { components, paths } from './api-schema'

type Schemas = components['schemas']

export type Permission = Schemas['PermissionConstants']
export type ShiftStatus = Schemas['ShiftStatusConstants']
export type BookingStatus = Schemas['BookingStatusConstants']
export type ClaimMode = Schemas['ClaimModeConstants']
export type Discipline = Schemas['DisciplineConstants']
export type CancellationReason = Schemas['CancellationReasonConstants']

export type CurrentUser = Schemas['CurrentUserModel']
export type TokenResult = Schemas['TokenResultModel']
export type Shift = Schemas['ShiftModel']
/** Every list endpoint answers with a page: `items` plus `totalItems`, so a list is never silently cut short. */
export type ShiftPage = Schemas['ShiftModelShiftFilterModelPaginatedResponseModel']
export type ShiftsForMePage = Schemas['ShiftModelShiftsForMeFilterModelPaginatedResponseModel']
export type BookingPage = Schemas['BookingModelBookingFilterModelPaginatedResponseModel']
export type NotificationPage =
  Schemas['NotificationLogModelNotificationLogFilterModelPaginatedResponseModel']
/** The largest page the API serves. Screens that group or search a whole window ask for it and say so when there is more. */
export const MAX_PAGE_SIZE = 500
/** The contract lists query parameters as `FacilityId`; ASP.NET binds them case-insensitively and the client sends camelCase. */
type CamelKeys<T> = { [K in keyof T as Uncapitalize<K & string>]: T[K] }
export type ShiftFilter = Partial<
  CamelKeys<NonNullable<paths['/api/v1/shift']['get']['parameters']['query']>>
>
export type PageParams = { pageNumber?: number; pageSize?: number; order?: string }
export type NotificationFilter = Partial<
  CamelKeys<NonNullable<paths['/api/v1/report/notification']['get']['parameters']['query']>>
>
export type SaveShift = Schemas['SaveShiftModel']
export type BulkCreateShift = Schemas['BulkCreateShiftModel']
export type Booking = Schemas['BookingModel']
export type ShiftRequest = Schemas['ShiftRequestModel']
export type Facility = Schemas['FacilityModel']
export type RateCard = Schemas['RateCardModel']
export type FacilityUnit = Schemas['FacilityUnitModel']
export type FacilityPreference = Schemas['FacilityPreferenceModel']
export type Clinician = Schemas['ClinicianModel']
export type UnmetRequirement = Schemas['UnmetRequirementModel']
export type EligibilityResult = Schemas['EligibilityResultModel']
export type EligibleClinician = Schemas['EligibleClinicianModel']
export type Availability = Schemas['AvailabilityModel']
export type FillRate = Schemas['FillRateModel']
export type NotificationLogEntry = Schemas['NotificationLogModel']
export type NotificationStatus = Schemas['NotificationStatusConstants']
export type NotificationChannel = Schemas['NotificationChannelConstants']
export type NotificationSettings = Schemas['NotificationSettingsModel']
export type AnalyticsGroupBy = Schemas['AnalyticsGroupByConstants']
export type FinancialReport = Schemas['FinancialReportModel']
export type FinancialRow = Schemas['FinancialRowModel']
export type FillRateReport = Schemas['FillRateReportModel']
export type FillRateRow = Schemas['FillRateRowModel']
export type TimeToFillReport = Schemas['TimeToFillReportModel']
export type IncentiveEffectReport = Schemas['IncentiveEffectReportModel']
export type ReliabilityReport = Schemas['ReliabilityReportModel']
export type UnmetDemandReport = Schemas['UnmetDemandReportModel']
export type SupplyDepthReport = Schemas['SupplyDepthReportModel']
export type OfferFunnelReport = Schemas['OfferFunnelReportModel']
export type EscalationFillReport = Schemas['EscalationFillReportModel']
export type EscalationPolicy = Schemas['EscalationPolicyModel']
export type EscalationStep = Schemas['EscalationStepModel']
export type EscalationAction = Schemas['EscalationActionConstants']
export type SaveEscalationPolicy = Schemas['SaveEscalationPolicyModel']
export type SaveEscalationStep = Schemas['SaveEscalationStepModel']
export type IncentiveRecommendation = Schemas['RecommendationModel']
export type IncentiveRecommendationFilter = Partial<
  CamelKeys<
    NonNullable<
      paths['/api/v1/facility/{facilityId}/recommendation/incentive']['get']['parameters']['query']
    >
  >
>
export type FacilityForecast = Schemas['FacilityForecastModel']
export type ForecastWeek = Schemas['ForecastWeekModel']
export type ForecastRow = Schemas['ForecastRowModel']
export type Swap = Schemas['SwapModel']
export type SwapBoard = Schemas['SwapBoardModel']
export type FavoriteFacility = Schemas['FavoriteFacilityModel']
export type ShiftMessage = Schemas['ShiftMessageModel']
export type SaveFacilityUnit = Schemas['SaveFacilityUnitModel']
export type Onboarding = Schemas['OnboardingModel']
export type SaveOnboardingProfile = Schemas['SaveOnboardingProfileModel']
export type UnitExperience = Schemas['UnitExperienceModel']
export type CredentialDocument = Schemas['CredentialDocumentModel']
export type CreateCredentialDocument = Schemas['CreateCredentialDocumentModel']
export type CredentialDocumentStatus = Schemas['CredentialDocumentStatusConstants']
export type CredentialExpiry = Schemas['CredentialExpiryModel']
export type CredentialExpiryRow = Schemas['CredentialExpiryRowModel']
export type CredentialExpiryPage =
  Schemas['CredentialExpiryRowModelCredentialExpiryFilterModelPaginatedResponseModel']
export type Earnings = Schemas['EarningsModel']
export type EarningLine = Schemas['EarningLineModel']
export type PayAdvance = Schemas['PayAdvanceModel']
export type AgencyForecast = Schemas['AgencyForecastModel']
export type AgencyForecastWeek = Schemas['AgencyForecastWeekModel']
export type ShiftType = Schemas['ShiftTypeConstants']
export type UnitType = Schemas['UnitTypeConstants']
export type FloatPool = Schemas['FloatPoolModel']
export type FloatPoolMember = Schemas['FloatPoolMemberModel']
export type ShiftEscalation = Schemas['ShiftEscalationModel']
export type EscalationTimelineItem = Schemas['EscalationTimelineItemModel']
export type FacilityValue = Schemas['FacilityValueModel']
export type SavingsPeriod = Schemas['SavingsPeriodModel']
export type BudgetLine = Schemas['BudgetLineModel']
export type Baseline = Schemas['BaselineModel']
export type Budget = Schemas['BudgetModel']
export type BudgetWarning = Schemas['BudgetWarningModel']
export type SaveBaseline = Schemas['SaveBaselineModel']
export type SaveBudget = Schemas['SaveBudgetModel']
export type BusinessReview = Schemas['BusinessReviewModel']
export type BusinessReviewEmail = Schemas['BusinessReviewEmailModel']
export type ComplianceRow = Schemas['ComplianceRowModel']
export type AuditEvent = Schemas['AuditEventModel']
export type AuditPage = Schemas['AuditEventModelAuditFilterModelPaginatedResponseModel']
export type AuditFilter = Partial<
  CamelKeys<NonNullable<paths['/api/v1/audit']['get']['parameters']['query']>>
>
export type NotificationKind = Schemas['NotificationKindConstants']
export type MessageTemplate = Schemas['MessageTemplateModel']
export type MessagePreview = Schemas['MessagePreviewModel']
export type SaveMessageTemplate = Schemas['SaveMessageTemplateModel']
export type OutboxMessage = Schemas['OutboxMessageModel']
export type Phone = Schemas['PhoneModel']
export type PhoneClinician = Schemas['PhoneClinicianModel']
export type PhoneText = Schemas['PhoneTextModel']
export type PhoneEmail = Schemas['PhoneEmailModel']
export type PhonePush = Schemas['PhonePushModel']
export type SmsConsent = Schemas['SmsConsentModel']
export type ConsentEvent = Schemas['ConsentEventModel']
export type SaveSmsConsent = Schemas['SaveSmsConsentModel']
export type OutboxPage = Schemas['OutboxSummaryModelOutboxFilterModelPaginatedResponseModel']
export type OutboxSummary = Schemas['OutboxSummaryModel']
export type OutboxFilter = Partial<
  CamelKeys<
    NonNullable<paths['/api/v1/clinician/{clinicianId}/message']['get']['parameters']['query']>
  >
>
export type BudgetCheck = Partial<
  CamelKeys<
    NonNullable<
      paths['/api/v1/facility/{facilityId}/value/budget-check']['get']['parameters']['query']
    >
  >
>
export type AnalyticsFilter = {
  from: string
  to: string
  facilityId?: string
  groupBy?: AnalyticsGroupBy
}

const BASE = (import.meta.env?.VITE_API_URL as string | undefined) ?? '/api/v1'

export class ApiError extends Error {
  readonly status: number

  constructor(status: number, message: string) {
    super(message)
    this.status = status
  }
}

/** Fired when a request that carried a bearer token comes back 401 (expired) or 423 (the server says sign in again). `AuthProvider` is the one listener (standards.md section 26). */
export const UNAUTHORIZED_EVENT = 'shiftmarketplace:unauthorized'

let tokenSource: () => string | null = () => null

export function setTokenSource(source: () => string | null) {
  tokenSource = source
}

async function json<T>(path: string, init: RequestInit = {}): Promise<T> {
  const token = tokenSource()
  const headers = new Headers(init.headers)
  if (token) headers.set('Authorization', `Bearer ${token}`)
  if (init.body !== undefined) headers.set('Content-Type', 'application/json')
  const res = await fetch(`${BASE}${path}`, { ...init, headers })
  if (!res.ok) {
    if (token && (res.status === 401 || res.status === 423) && typeof window !== 'undefined')
      window.dispatchEvent(new Event(UNAUTHORIZED_EVENT))
    let message = `Request to ${path} failed with status ${res.status}`
    try {
      const body = (await res.json()) as { detail?: string; title?: string }
      message = body.detail ?? body.title ?? message
    } catch {
      // not JSON; keep the status-based message
    }
    throw new ApiError(res.status, message)
  }
  if (res.status === 204) return undefined as T
  const text = await res.text()
  return (text ? JSON.parse(text) : undefined) as T
}

function qs(params?: Record<string, string | number | boolean | undefined | null>): string {
  const search = new URLSearchParams()
  for (const [k, v] of Object.entries(params ?? {}))
    if (v !== undefined && v !== null && v !== '') search.set(k, String(v))
  const text = search.toString()
  return text ? `?${text}` : ''
}

const get = <T>(path: string) => json<T>(path)
const post = <T>(path: string, body?: unknown) =>
  json<T>(path, { method: 'POST', body: JSON.stringify(body ?? {}) })
const put = <T>(path: string, body: unknown) =>
  json<T>(path, { method: 'PUT', body: JSON.stringify(body) })
const del = (path: string) => json<void>(path, { method: 'DELETE' })

export const login = (body: { email: string; password: string }) =>
  post<TokenResult>('/auth/login', body)
export const fetchMe = () => get<CurrentUser>('/auth/me')

// clinician side
export const fetchShiftsForMe = (page?: PageParams) =>
  get<ShiftsForMePage>(`/eligibility/shifts-for-me${qs({ ...page })}`)
export const fetchShift = (id: string) => get<Shift>(`/shift/${id}`)
export const fetchMyEligibility = (id: string) =>
  get<EligibilityResult>(`/eligibility/shift/${id}/mine`)
export const claimShift = (id: string) => post<Booking>(`/shift/${id}/claim`)
export const requestShift = (id: string, note?: string) =>
  post<ShiftRequest>(`/shift/${id}/request`, { note })
export const withdrawRequest = (id: string) => del(`/shift/${id}/request`)
export const fetchMyBookings = (page?: PageParams) =>
  get<BookingPage>(`/booking/mine${qs({ ...page })}`)
export const cancelBooking = (id: string, reason: CancellationReason) =>
  post<Booking>(`/booking/${id}/cancel`, { reason })
export type CheckPoint = { latitude?: number; longitude?: number; acceptOutside?: boolean }
export const checkIn = (id: string, point: CheckPoint = {}) =>
  post<Booking>(`/booking/${id}/check-in`, point)
export const checkOut = (id: string, point: CheckPoint = {}) =>
  post<Booking>(`/booking/${id}/check-out`, point)
export type SignOffItem = Schemas['SignOffItemModel']
export type SaveSignOff = Schemas['SaveSignOffModel']
export const fetchSignOffs = (signed: boolean) => get<SignOffItem[]>(`/sign-off${qs({ signed })}`)
export const approveSignOff = (bookingId: string, body: SaveSignOff) =>
  post<SignOffItem>(`/sign-off/${bookingId}`, body)
export const rateBooking = (id: string, stars: number, note?: string) =>
  post<unknown>(`/booking/${id}/rating`, { stars, note })
export const fetchMyClinician = () => get<Clinician>('/clinician/me')
export const fetchAvailability = (clinicianId: string) =>
  get<Availability[]>(`/clinician/${clinicianId}/availability`)
export const addAvailability = (clinicianId: string, body: unknown) =>
  post<Availability>(`/clinician/${clinicianId}/availability`, body)
export const removeAvailability = (clinicianId: string, id: string) =>
  del(`/clinician/${clinicianId}/availability/${id}`)

// facility and agency side
export const fetchFacilities = () => get<Facility[]>('/facility')
export const fetchUnits = (facilityId: string) =>
  get<FacilityUnit[]>(`/facility/${facilityId}/unit`)
export const fetchShifts = (filter?: ShiftFilter) => get<ShiftPage>(`/shift${qs({ ...filter })}`)
export const createShift = (body: SaveShift) => post<Shift>('/shift', body)
export const createShiftsBulk = (body: BulkCreateShift) => post<Shift[]>('/shift/bulk', body)
export const postShift = (id: string) => post<Shift>(`/shift/${id}/post`)
export const cancelShift = (id: string, reason: CancellationReason) =>
  post<Shift>(`/shift/${id}/cancel`, { reason })
export const addIncentive = (id: string, incentiveAmount: number, incentiveNote: string) =>
  put<Shift>(`/shift/${id}/incentive`, { incentiveAmount, incentiveNote })
export const fetchRequests = (shiftId: string) => get<ShiftRequest[]>(`/shift/${shiftId}/request`)
export const acceptRequest = (shiftId: string, requestId: string) =>
  post<Booking>(`/shift/${shiftId}/request/${requestId}/accept`)
export const declineRequest = (shiftId: string, requestId: string) =>
  put<void>(`/shift/${shiftId}/request/${requestId}/decline`, {})
export const fetchEligibleClinicians = (shiftId: string) =>
  get<EligibleClinician[]>(`/eligibility/shift/${shiftId}/clinicians`)
export const fetchFavorites = (facilityId: string) =>
  get<FacilityPreference[]>(`/facility/${facilityId}/favorite`)
export const addFavorite = (facilityId: string, clinicianId: string) =>
  post<FacilityPreference[]>(`/facility/${facilityId}/favorite`, { clinicianId })
export const removeFavorite = (facilityId: string, clinicianId: string) =>
  del(`/facility/${facilityId}/favorite/${clinicianId}`)
export const fetchBlocks = (facilityId: string) =>
  get<FacilityPreference[]>(`/facility/${facilityId}/block`)
export const removeBlock = (facilityId: string, clinicianId: string) =>
  del(`/facility/${facilityId}/block/${clinicianId}`)

export const fetchEscalation = (facilityId: string) =>
  get<EscalationPolicy>(`/facility/${facilityId}/escalation`)
export const saveEscalation = (facilityId: string, body: SaveEscalationPolicy) =>
  put<EscalationPolicy>(`/facility/${facilityId}/escalation`, body)
export const fetchIncentiveRecommendation = (
  facilityId: string,
  f: IncentiveRecommendationFilter,
) => get<IncentiveRecommendation>(`/facility/${facilityId}/recommendation/incentive${qs({ ...f })}`)
export const fetchFacilityForecast = (facilityId: string) =>
  get<FacilityForecast>(`/facility/${facilityId}/forecast`)
export const fetchSwaps = () => get<SwapBoard>('/swap')
export const fetchSwapApprovals = () => get<Swap[]>('/swap/approvals')
export const offerSwap = (bookingId: string, note: string) =>
  post<Swap>(`/swap/booking/${bookingId}`, { note: note.trim() || null })
export const takeSwap = (swapId: string) => post<Swap>(`/swap/${swapId}/take`)
export const withdrawSwap = (swapId: string) => json<Swap>(`/swap/${swapId}`, { method: 'DELETE' })
export const approveSwap = (swapId: string) => post<Swap>(`/swap/${swapId}/approve`)
export const declineSwap = (swapId: string) => post<Swap>(`/swap/${swapId}/decline`)
export const fetchFavoriteFacilities = (clinicianId: string) =>
  get<FavoriteFacility[]>(`/clinician/${clinicianId}/favorite-facility`)
export const addFavoriteFacility = (clinicianId: string, facilityId: string) =>
  post<FavoriteFacility[]>(`/clinician/${clinicianId}/favorite-facility`, { facilityId })
export const removeFavoriteFacility = (clinicianId: string, facilityId: string) =>
  json<FavoriteFacility[]>(`/clinician/${clinicianId}/favorite-facility/${facilityId}`, {
    method: 'DELETE',
  })
/** Saves a facility with some fields changed. The API replaces the whole record, so every field is sent. */
const updateFacility = (facility: Facility, changes: Partial<Schemas['SaveFacilityModel']>) =>
  put<Facility>(`/facility/${facility.facilityId}`, {
    name: facility.name,
    timeZoneId: facility.timeZoneId,
    addressLine1: facility.addressLine1,
    city: facility.city,
    state: facility.state,
    postalCode: facility.postalCode,
    latitude: facility.latitude,
    longitude: facility.longitude,
    contactEmail: facility.contactEmail,
    claimMode: facility.claimMode,
    clinicianCancelWindowHours: facility.clinicianCancelWindowHours,
    swapNeedsApproval: facility.swapNeedsApproval,
    orientationNote: facility.orientationNote,
    geofenceRadiusMeters: facility.geofenceRadiusMeters,
    facilityCancelWindowHours: facility.facilityCancelWindowHours,
    facilityCancelFeeAmount: facility.facilityCancelFeeAmount,
    lateCheckInGraceMinutes: facility.lateCheckInGraceMinutes,
    isActive: facility.isActive,
    ...changes,
  })
export const setFacilitySwapApproval = (facility: Facility, swapNeedsApproval: boolean) =>
  updateFacility(facility, { swapNeedsApproval })
export const setFacilityGeofence = (facility: Facility, geofenceRadiusMeters: number) =>
  updateFacility(facility, { geofenceRadiusMeters })
export const setFacilityOrientationNote = (facility: Facility, orientationNote: string) =>
  updateFacility(facility, { orientationNote })
export const saveFacilityUnit = (
  facilityId: string,
  unit: FacilityUnit,
  changes: Partial<SaveFacilityUnit>,
) =>
  put<FacilityUnit>(`/facility/${facilityId}/unit/${unit.facilityUnitId}`, {
    name: unit.name,
    unitType: unit.unitType,
    isActive: unit.isActive,
    arrivalInstructions: unit.arrivalInstructions,
    parkingNotes: unit.parkingNotes,
    reportToName: unit.reportToName,
    reportToPhone: unit.reportToPhone,
    ...changes,
  })
export const fetchShiftMessages = (bookingId: string) =>
  get<ShiftMessage[]>(`/booking/${bookingId}/message`)
export const sendShiftMessage = (bookingId: string, body: string) =>
  post<ShiftMessage>(`/booking/${bookingId}/message`, { body })
export const fetchEarnings = (clinicianId: string) =>
  get<Earnings>(`/clinician/${clinicianId}/earnings`)
export const requestPayAdvance = (clinicianId: string, bookingIds: string[]) =>
  post<PayAdvance>(`/clinician/${clinicianId}/earnings/advance`, { bookingIds })
export const fetchAgencyForecast = () => get<AgencyForecast>('/analytics/forecast')
export const fetchFloatPool = (facilityId: string) =>
  get<FloatPool>(`/facility/${facilityId}/float-pool`)
export const addFloatPoolMember = (facilityId: string, body: Schemas['AddFloatPoolMemberModel']) =>
  post<FloatPool>(`/facility/${facilityId}/float-pool/member`, body)
export const removeFloatPoolMember = (facilityId: string, clinicianId: string) =>
  json<FloatPool>(`/facility/${facilityId}/float-pool/member/${clinicianId}`, { method: 'DELETE' })
export const saveFloatPoolSettings = (facilityId: string, firstMinutes: number) =>
  put<FloatPool>(`/facility/${facilityId}/float-pool/settings`, { firstMinutes })
export const fetchShiftEscalation = (shiftId: string) =>
  get<ShiftEscalation>(`/shift/${shiftId}/escalation`)

// agency staff
export const fetchClinicians = () => get<Clinician[]>('/clinician')
export const fetchEligibility = (shiftId: string, clinicianId: string) =>
  get<EligibilityResult>(`/eligibility/shift/${shiftId}/clinician/${clinicianId}`)
export const fetchFillRates = (fromDate: string, toDate: string) =>
  get<FillRate[]>(`/report/fill-rate${qs({ fromDate, toDate })}`)
export const fetchNotifications = (filter?: NotificationFilter) =>
  get<NotificationPage>(`/report/notification${qs({ ...filter })}`)
export const fetchNotificationSettings = () =>
  get<NotificationSettings>('/report/notification-settings')
export const updateNotificationSettings = (body: NotificationSettings) =>
  put<NotificationSettings>('/report/notification-settings', body)

// analytics (AnalyticsView; pay cost and margin only come back for MarginView)
const analytics = <T>(name: string, f: AnalyticsFilter) =>
  get<T>(
    `/analytics/${name}${qs({ from: f.from, to: f.to, facilityId: f.facilityId, groupBy: f.groupBy })}`,
  )
export const fetchFinancials = (f: AnalyticsFilter) => analytics<FinancialReport>('financials', f)
export const fetchFillRateReport = (f: AnalyticsFilter) => analytics<FillRateReport>('fill-rate', f)
export const fetchTimeToFill = (f: AnalyticsFilter) =>
  analytics<TimeToFillReport>('time-to-fill', f)
export const fetchIncentiveEffect = (f: AnalyticsFilter) =>
  analytics<IncentiveEffectReport>('incentive-effect', f)
export const fetchReliability = (f: AnalyticsFilter) =>
  analytics<ReliabilityReport>('reliability', f)
export const fetchUnmetDemand = (f: AnalyticsFilter) =>
  analytics<UnmetDemandReport>('unmet-demand', f)
export const fetchSupplyDepth = (f: AnalyticsFilter) =>
  analytics<SupplyDepthReport>('supply-depth', f)
export const fetchOfferFunnel = (f: AnalyticsFilter) =>
  analytics<OfferFunnelReport>('offer-funnel', f)
export const fetchEscalationFill = (f: AnalyticsFilter) =>
  analytics<EscalationFillReport>('escalation-fill', f)

// facility value: savings, budgets, baselines (ValueView; baselines BaselineManage; budgets BudgetManage)
const value = (facilityId: string) => `/facility/${facilityId}/value`
export const fetchFacilityValue = (facilityId: string) => get<FacilityValue>(value(facilityId))
export const fetchBudgetCheck = (facilityId: string, check: BudgetCheck) =>
  get<BudgetWarning>(`${value(facilityId)}/budget-check${qs({ ...check })}`)
export const fetchBaselines = (facilityId: string) =>
  get<Baseline[]>(`${value(facilityId)}/baseline`)
export const saveBaseline = (facilityId: string, body: SaveBaseline) =>
  put<Baseline>(`${value(facilityId)}/baseline`, body)
export const deleteBaseline = (facilityId: string, id: string) =>
  del(`${value(facilityId)}/baseline/${id}`)
export const fetchBudgets = (facilityId: string, year: number) =>
  get<Budget[]>(`${value(facilityId)}/budget${qs({ year })}`)
export const saveBudget = (facilityId: string, body: SaveBudget) =>
  put<Budget>(`${value(facilityId)}/budget`, body)
export const deleteBudget = (facilityId: string, id: string) =>
  del(`${value(facilityId)}/budget/${id}`)
export const fetchRateCards = (facilityId: string) =>
  get<RateCard[]>(`/facility/${facilityId}/rate-card`)

/** Fetches a file with the bearer token and hands it to the browser as a download (a plain link cannot carry the token). */
export async function download(path: string, fallbackName: string): Promise<void> {
  const token = tokenSource()
  const res = await fetch(`${BASE}${path}`, {
    headers: token ? { Authorization: `Bearer ${token}` } : undefined,
  })
  if (!res.ok) throw new ApiError(res.status, `The download failed with status ${res.status}`)
  const named = /filename\*?=(?:UTF-8'')?"?([^";]+)"?/i.exec(
    res.headers.get('Content-Disposition') ?? '',
  )
  const url = URL.createObjectURL(await res.blob())
  const link = document.createElement('a')
  link.href = url
  link.download = named?.[1] ?? fallbackName
  document.body.append(link)
  link.click()
  link.remove()
  URL.revokeObjectURL(url)
}

// business review, compliance export, audit log (step 27)
const review = (facilityId: string, month: string) =>
  `/facility/${facilityId}/business-review/${month}`
export const fetchBusinessReview = (facilityId: string, month: string) =>
  get<BusinessReview>(review(facilityId, month))
export const emailBusinessReview = (facilityId: string, month: string) =>
  post<BusinessReviewEmail>(`${review(facilityId, month)}/email`)
export const downloadBusinessReviewPdf = (facilityId: string, month: string) =>
  download(`${review(facilityId, month)}/pdf`, `business-review-${month}.pdf`)

const compliance = (facilityId: string, from: string, to: string) =>
  `/facility/${facilityId}/compliance${qs({ from, to })}`
export const fetchCompliance = (facilityId: string, from: string, to: string) =>
  get<ComplianceRow[]>(compliance(facilityId, from, to))
export const downloadCompliance = (facilityId: string, from: string, to: string) =>
  download(
    compliance(facilityId, from, to).replace('/compliance?', '/compliance/export?'),
    'compliance.csv',
  )

export const fetchAudit = (filter: AuditFilter & PageParams) =>
  get<AuditPage>(`/audit${qs({ ...filter })}`)
export const downloadAudit = (filter: AuditFilter) =>
  download(`/audit/export${qs({ ...filter })}`, 'audit.csv')

// messages: what was sent, the wording behind it, and the short link in a text
export const fetchOutboxMessage = (id: string) => get<OutboxMessage>(`/outbox/${id}`)
export const fetchClinicianMessages = (clinicianId: string, filter: OutboxFilter & PageParams) =>
  get<OutboxPage>(`/clinician/${clinicianId}/message${qs({ ...filter })}`)
export const fetchClinicianMessage = (clinicianId: string, id: string) =>
  get<OutboxMessage>(`/clinician/${clinicianId}/message/${id}`)
export const fetchMessageTemplates = () => get<MessageTemplate[]>('/message-template')
export const saveMessageTemplate = (
  kind: NotificationKind,
  channel: NotificationChannel,
  body: SaveMessageTemplate,
) => put<MessageTemplate>(`/message-template/${kind}/${channel}`, body)
export const resetMessageTemplate = (kind: NotificationKind, channel: NotificationChannel) =>
  del(`/message-template/${kind}/${channel}`)
export const previewMessageTemplate = (
  kind: NotificationKind,
  channel: NotificationChannel,
  body: SaveMessageTemplate,
) => post<MessagePreview>(`/message-template/${kind}/${channel}/preview`, body)
export const resolveShortLink = (code: string) =>
  get<{ shiftId: string }>(`/short-link/${encodeURIComponent(code)}`)

// text-message consent (step 29)
export const fetchSmsConsent = (clinicianId: string) =>
  get<SmsConsent>(`/clinician/${clinicianId}/sms-consent`)
export const saveSmsConsent = (clinicianId: string, body: SaveSmsConsent) =>
  put<SmsConsent>(`/clinician/${clinicianId}/sms-consent`, body)

// the clinician's phone (step 30)
export const fetchPhoneClinicians = () => get<PhoneClinician[]>('/phone')
export const fetchPhone = (clinicianId: string) => get<Phone>(`/phone/${clinicianId}`)
export const replyOnPhone = (clinicianId: string, body: string) =>
  post<Phone>(`/phone/${clinicianId}/reply`, { body })

// onboarding, credential uploads and their review, the expiry radar (step 37)
export const fetchOnboarding = (clinicianId: string) =>
  get<Onboarding>(`/clinician/${clinicianId}/onboarding`)
export const saveOnboardingProfile = (clinicianId: string, body: SaveOnboardingProfile) =>
  put<Onboarding>(`/clinician/${clinicianId}/onboarding/profile`, body)
export const completeOnboarding = (clinicianId: string) =>
  post<Onboarding>(`/clinician/${clinicianId}/onboarding/complete`)
export const fetchUnitExperience = (clinicianId: string) =>
  get<UnitExperience[]>(`/clinician/${clinicianId}/unit-experience`)
export const saveUnitExperience = (clinicianId: string, unitType: UnitType, years: number) =>
  put<UnitExperience[]>(`/clinician/${clinicianId}/unit-experience`, { unitType, years })
export const fetchCredentialDocuments = (clinicianId: string) =>
  get<CredentialDocument[]>(`/clinician/${clinicianId}/credential-document`)
export const uploadCredentialDocument = (clinicianId: string, body: CreateCredentialDocument) =>
  post<CredentialDocument>(`/clinician/${clinicianId}/credential-document`, body)
export const downloadCredentialDocument = (clinicianId: string, documentId: string, name: string) =>
  download(`/clinician/${clinicianId}/credential-document/${documentId}/file`, name)
export const fetchCredentialReview = (status?: CredentialDocumentStatus) =>
  get<CredentialDocument[]>(`/credential-review${qs({ status })}`)
export const approveCredentialDocument = (documentId: string, expiresOn?: string) =>
  post<CredentialDocument>(`/credential-review/${documentId}/approve`, { expiresOn })
export const rejectCredentialDocument = (documentId: string, reason: string) =>
  post<CredentialDocument>(`/credential-review/${documentId}/reject`, { reason })
export const fetchCredentialExpiry = (days: number, discipline?: Discipline, page?: PageParams) =>
  get<CredentialExpiryPage>(`/credential-expiry${qs({ days, discipline, ...page })}`)
export const fetchCredentialExpirySummary = (days: number, discipline?: Discipline) =>
  get<CredentialExpiry>(`/credential-expiry/summary${qs({ days, discipline })}`)
