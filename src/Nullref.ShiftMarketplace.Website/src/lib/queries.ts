import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { demoFrozen } from './demoAccounts'
import * as api from './api'
import type { NotificationFilter, PageParams, ShiftFilter } from './api'

/** The one place components get server data (standards.md section 26): hooks over a single `queryKeys` factory. */
export const queryKeys = {
  shiftsForMe: (page?: PageParams) => ['shifts-for-me', page ?? {}] as const,
  shift: (id: string) => ['shift', id] as const,
  shifts: (filter?: ShiftFilter) => ['shifts', filter ?? {}] as const,
  eligibility: (id: string) => ['eligibility', id] as const,
  myBookings: (page?: PageParams) => ['my-bookings', page ?? {}] as const,
  myClinician: ['my-clinician'] as const,
  availability: (id: string) => ['availability', id] as const,
  facilities: ['facilities'] as const,
  units: (facilityId: string) => ['units', facilityId] as const,
  requests: (shiftId: string) => ['requests', shiftId] as const,
  eligibleClinicians: (shiftId: string) => ['eligible-clinicians', shiftId] as const,
  favorites: (facilityId: string) => ['favorites', facilityId] as const,
  blocks: (facilityId: string) => ['blocks', facilityId] as const,
  escalation: (facilityId: string) => ['escalation', facilityId] as const,
  floatPool: (facilityId: string) => ['float-pool', facilityId] as const,
  shiftEscalation: (shiftId: string) => ['shift-escalation', shiftId] as const,
  clinicians: ['clinicians'] as const,
  fillRates: (from: string, to: string) => ['fill-rates', from, to] as const,
  notifications: (filter?: NotificationFilter) => ['notifications', filter ?? {}] as const,
  notificationSettings: ['notification-settings'] as const,
  rateCards: (facilityId: string) => ['rate-cards', facilityId] as const,
  facilityValue: (facilityId: string) => ['facility-value', facilityId] as const,
  budgetCheck: (facilityId: string, check: api.BudgetCheck) =>
    ['budget-check', facilityId, check] as const,
  baselines: (facilityId: string) => ['baselines', facilityId] as const,
  budgets: (facilityId: string, year: number) => ['budgets', facilityId, year] as const,
  analytics: (report: string, filter: api.AnalyticsFilter) =>
    ['analytics', report, filter] as const,
}

export const useShiftsForMe = (page?: PageParams) =>
  useQuery({
    queryKey: queryKeys.shiftsForMe(page),
    queryFn: () => api.fetchShiftsForMe(page),
    placeholderData: keepPreviousData,
  })
export const useShift = (id: string) =>
  useQuery({ queryKey: queryKeys.shift(id), queryFn: () => api.fetchShift(id) })
export const useShifts = (filter?: ShiftFilter, enabled = true) =>
  useQuery({
    queryKey: queryKeys.shifts(filter),
    queryFn: () => api.fetchShifts(filter),
    enabled,
    placeholderData: keepPreviousData,
  })
export const useMyEligibility = (id: string) =>
  useQuery({ queryKey: queryKeys.eligibility(id), queryFn: () => api.fetchMyEligibility(id) })
export const useMyBookings = (page?: PageParams) =>
  useQuery({
    queryKey: queryKeys.myBookings(page),
    queryFn: () => api.fetchMyBookings(page),
    placeholderData: keepPreviousData,
  })
export const useMyClinician = (enabled = true) =>
  useQuery({ queryKey: queryKeys.myClinician, queryFn: api.fetchMyClinician, enabled })
export const useAvailability = (id: string | undefined) =>
  useQuery({
    queryKey: queryKeys.availability(id ?? ''),
    queryFn: () => api.fetchAvailability(id!),
    enabled: !!id,
  })
export const useFacilities = () =>
  useQuery({ queryKey: queryKeys.facilities, queryFn: api.fetchFacilities })
export const useUnits = (facilityId: string | undefined) =>
  useQuery({
    queryKey: queryKeys.units(facilityId ?? ''),
    queryFn: () => api.fetchUnits(facilityId!),
    enabled: !!facilityId,
  })
export const useRequests = (shiftId: string) =>
  useQuery({ queryKey: queryKeys.requests(shiftId), queryFn: () => api.fetchRequests(shiftId) })
export const useEligibleClinicians = (shiftId: string) =>
  useQuery({
    queryKey: queryKeys.eligibleClinicians(shiftId),
    queryFn: () => api.fetchEligibleClinicians(shiftId),
  })
export const useFavorites = (facilityId: string | undefined) =>
  useQuery({
    queryKey: queryKeys.favorites(facilityId ?? ''),
    queryFn: () => api.fetchFavorites(facilityId!),
    enabled: !!facilityId,
  })
export const useBlocks = (facilityId: string | undefined) =>
  useQuery({
    queryKey: queryKeys.blocks(facilityId ?? ''),
    queryFn: () => api.fetchBlocks(facilityId!),
    enabled: !!facilityId,
  })
export const useClinicians = () =>
  useQuery({ queryKey: queryKeys.clinicians, queryFn: api.fetchClinicians })
export const useFillRates = (from: string, to: string) =>
  useQuery({ queryKey: queryKeys.fillRates(from, to), queryFn: () => api.fetchFillRates(from, to) })
export const useNotifications = (filter?: NotificationFilter) =>
  useQuery({
    queryKey: queryKeys.notifications(filter),
    queryFn: () => api.fetchNotifications(filter),
    placeholderData: keepPreviousData,
  })
export const useNotificationSettings = () =>
  useQuery({ queryKey: queryKeys.notificationSettings, queryFn: api.fetchNotificationSettings })

const useAnalytics = <T>(
  report: string,
  filter: api.AnalyticsFilter,
  fn: (f: api.AnalyticsFilter) => Promise<T>,
) =>
  useQuery({
    queryKey: queryKeys.analytics(report, filter),
    queryFn: () => fn(filter),
    placeholderData: keepPreviousData,
  })
export const useFinancials = (f: api.AnalyticsFilter) =>
  useAnalytics('financials', f, api.fetchFinancials)
export const useFillRateReport = (f: api.AnalyticsFilter) =>
  useAnalytics('fill-rate', f, api.fetchFillRateReport)
export const useTimeToFill = (f: api.AnalyticsFilter) =>
  useAnalytics('time-to-fill', f, api.fetchTimeToFill)
export const useIncentiveEffect = (f: api.AnalyticsFilter) =>
  useAnalytics('incentive-effect', f, api.fetchIncentiveEffect)
export const useReliability = (f: api.AnalyticsFilter) =>
  useAnalytics('reliability', f, api.fetchReliability)
export const useUnmetDemand = (f: api.AnalyticsFilter) =>
  useAnalytics('unmet-demand', f, api.fetchUnmetDemand)
export const useSupplyDepth = (f: api.AnalyticsFilter) =>
  useAnalytics('supply-depth', f, api.fetchSupplyDepth)
export const useOfferFunnel = (f: api.AnalyticsFilter) =>
  useAnalytics('offer-funnel', f, api.fetchOfferFunnel)
export const useEscalationFill = (f: api.AnalyticsFilter) =>
  useAnalytics('escalation-fill', f, api.fetchEscalationFill)
export const useEscalation = (facilityId: string | undefined) =>
  useQuery({
    queryKey: queryKeys.escalation(facilityId ?? ''),
    queryFn: () => api.fetchEscalation(facilityId!),
    enabled: !!facilityId,
  })
export const useIncentiveRecommendation = (
  facilityId: string | undefined,
  filter: api.IncentiveRecommendationFilter,
  enabled: boolean,
) =>
  useQuery({
    queryKey: ['incentive-recommendation', facilityId ?? '', filter] as const,
    queryFn: () => api.fetchIncentiveRecommendation(facilityId!, filter),
    enabled: enabled && !!facilityId,
    placeholderData: keepPreviousData,
  })
export const useFacilityForecast = (facilityId: string | undefined, enabled = true) =>
  useQuery({
    queryKey: ['forecast', facilityId ?? ''] as const,
    queryFn: () => api.fetchFacilityForecast(facilityId!),
    enabled: enabled && !!facilityId,
  })
export const useSwaps = () => useQuery({ queryKey: ['swaps'] as const, queryFn: api.fetchSwaps })
export const useSwapApprovals = (enabled = true) =>
  useQuery({ queryKey: ['swap-approvals'] as const, queryFn: api.fetchSwapApprovals, enabled })
export const useOfferSwap = () =>
  useAction((v: { bookingId: string; note: string }) => api.offerSwap(v.bookingId, v.note))
export const useTakeSwap = () => useAction((id: string) => api.takeSwap(id))
export const useWithdrawSwap = () => useAction((id: string) => api.withdrawSwap(id))
export const useApproveSwap = () => useAction((id: string) => api.approveSwap(id))
export const useDeclineSwap = () => useAction((id: string) => api.declineSwap(id))
export const useFavoriteFacilities = (clinicianId: string | undefined) =>
  useQuery({
    queryKey: ['favorite-facilities', clinicianId ?? ''] as const,
    queryFn: () => api.fetchFavoriteFacilities(clinicianId!),
    enabled: !!clinicianId,
  })
export const useSetFavoriteFacility = () =>
  useAction((v: { clinicianId: string; facilityId: string; favorite: boolean }) =>
    v.favorite
      ? api.addFavoriteFacility(v.clinicianId, v.facilityId)
      : api.removeFavoriteFacility(v.clinicianId, v.facilityId),
  )
export const useSetSwapApproval = () =>
  useAction((v: { facility: api.Facility; swapNeedsApproval: boolean }) =>
    api.setFacilitySwapApproval(v.facility, v.swapNeedsApproval),
  )
export const useEarnings = (clinicianId: string | undefined) =>
  useQuery({
    queryKey: ['earnings', clinicianId ?? ''] as const,
    queryFn: () => api.fetchEarnings(clinicianId!),
    enabled: !!clinicianId,
  })
export const useRequestPayAdvance = () =>
  useAction((v: { clinicianId: string; bookingIds: string[] }) =>
    api.requestPayAdvance(v.clinicianId, v.bookingIds),
  )
export const useAgencyForecast = () =>
  useQuery({ queryKey: ['forecast', 'agency'] as const, queryFn: api.fetchAgencyForecast })
export const useFloatPool = (facilityId: string | undefined) =>
  useQuery({
    queryKey: queryKeys.floatPool(facilityId ?? ''),
    queryFn: () => api.fetchFloatPool(facilityId!),
    enabled: !!facilityId,
  })
export const useAddFloatPoolMember = () =>
  useAction((v: { facilityId: string; email: string; homeUnitIds: string[] }) =>
    api.addFloatPoolMember(v.facilityId, { email: v.email, homeUnitIds: v.homeUnitIds }),
  )
export const useRemoveFloatPoolMember = () =>
  useAction((v: { facilityId: string; clinicianId: string }) =>
    api.removeFloatPoolMember(v.facilityId, v.clinicianId),
  )
export const useSaveFloatPoolSettings = () =>
  useAction((v: { facilityId: string; firstMinutes: number }) =>
    api.saveFloatPoolSettings(v.facilityId, v.firstMinutes),
  )
export const useShiftEscalation = (shiftId: string) =>
  useQuery({
    queryKey: queryKeys.shiftEscalation(shiftId),
    queryFn: () => api.fetchShiftEscalation(shiftId),
  })
export const useSaveEscalation = () =>
  useAction((v: { facilityId: string; body: api.SaveEscalationPolicy }) =>
    api.saveEscalation(v.facilityId, v.body),
  )

export const useRateCards = (facilityId: string | undefined) =>
  useQuery({
    queryKey: queryKeys.rateCards(facilityId ?? ''),
    queryFn: () => api.fetchRateCards(facilityId!),
    enabled: !!facilityId,
  })
export const useFacilityValue = (facilityId: string | undefined) =>
  useQuery({
    queryKey: queryKeys.facilityValue(facilityId ?? ''),
    queryFn: () => api.fetchFacilityValue(facilityId!),
    enabled: !!facilityId,
  })
export const useBusinessReview = (facilityId: string | undefined, month: string) =>
  useQuery({
    queryKey: ['businessReview', facilityId ?? '', month],
    queryFn: () => api.fetchBusinessReview(facilityId!, month),
    enabled: !!facilityId,
  })
export const useEmailBusinessReview = () =>
  useAction((v: { facilityId: string; month: string }) =>
    api.emailBusinessReview(v.facilityId, v.month),
  )
export const useCompliance = (facilityId: string | undefined, from: string, to: string) =>
  useQuery({
    queryKey: ['compliance', facilityId ?? '', from, to],
    queryFn: () => api.fetchCompliance(facilityId!, from, to),
    enabled: !!facilityId && !!from && !!to && from <= to,
  })
export const useAudit = (filter: api.AuditFilter & api.PageParams) =>
  useQuery({
    queryKey: ['audit', filter],
    queryFn: () => api.fetchAudit(filter),
    placeholderData: keepPreviousData,
  })
export const useOutboxMessage = (id: string | null) =>
  useQuery({
    queryKey: ['outbox-message', id],
    queryFn: () => api.fetchOutboxMessage(id!),
    enabled: !!id,
  })
export const useClinicianMessages = (
  clinicianId: string | undefined,
  filter: api.OutboxFilter & api.PageParams,
) =>
  useQuery({
    queryKey: ['clinician-messages', clinicianId ?? '', filter],
    queryFn: () => api.fetchClinicianMessages(clinicianId!, filter),
    enabled: !!clinicianId,
    placeholderData: keepPreviousData,
  })
export const useClinicianMessage = (clinicianId: string | undefined, id: string | null) =>
  useQuery({
    queryKey: ['clinician-message', clinicianId ?? '', id],
    queryFn: () => api.fetchClinicianMessage(clinicianId!, id!),
    enabled: !!clinicianId && !!id,
  })
export const useMessageTemplates = () =>
  useQuery({ queryKey: ['message-templates'], queryFn: api.fetchMessageTemplates })
export const useSaveMessageTemplate = () =>
  useAction(
    (v: {
      kind: api.NotificationKind
      channel: api.NotificationChannel
      body: api.SaveMessageTemplate
    }) => api.saveMessageTemplate(v.kind, v.channel, v.body),
  )
export const useResetMessageTemplate = () =>
  useAction((v: { kind: api.NotificationKind; channel: api.NotificationChannel }) =>
    api.resetMessageTemplate(v.kind, v.channel),
  )
export const useMessagePreview = () =>
  useMutation({
    mutationFn: (v: {
      kind: api.NotificationKind
      channel: api.NotificationChannel
      body: api.SaveMessageTemplate
    }) => api.previewMessageTemplate(v.kind, v.channel, v.body),
  })
export const useSmsConsent = (clinicianId: string | undefined) =>
  useQuery({
    queryKey: ['sms-consent', clinicianId ?? ''],
    queryFn: () => api.fetchSmsConsent(clinicianId!),
    enabled: !!clinicianId,
  })
export const useSaveSmsConsent = () =>
  useAction((v: { clinicianId: string; body: api.SaveSmsConsent }) =>
    api.saveSmsConsent(v.clinicianId, v.body),
  )
/** The phone is polled, so an offer made on another screen arrives on this one within seconds. */
export const usePhoneClinicians = () =>
  useQuery({ queryKey: ['phone-clinicians'], queryFn: api.fetchPhoneClinicians })
export const usePhone = (clinicianId: string | undefined) =>
  useQuery({
    queryKey: ['phone', clinicianId ?? ''],
    queryFn: () => api.fetchPhone(clinicianId!),
    enabled: !!clinicianId,
    refetchInterval: 3000,
    placeholderData: keepPreviousData,
  })
export const usePhoneReply = () =>
  useAction((v: { clinicianId: string; body: string }) => api.replyOnPhone(v.clinicianId, v.body))
export const useShortLink = (code: string | undefined) =>
  useQuery({
    queryKey: ['short-link', code ?? ''],
    queryFn: () => api.resolveShortLink(code!),
    enabled: !!code,
    retry: false,
  })
export const useBudgetCheck = (
  facilityId: string | undefined,
  check: api.BudgetCheck,
  enabled: boolean,
) =>
  useQuery({
    queryKey: queryKeys.budgetCheck(facilityId ?? '', check),
    queryFn: () => api.fetchBudgetCheck(facilityId!, check),
    enabled: enabled && !!facilityId,
    placeholderData: keepPreviousData,
  })
export const useBaselines = (facilityId: string | undefined) =>
  useQuery({
    queryKey: queryKeys.baselines(facilityId ?? ''),
    queryFn: () => api.fetchBaselines(facilityId!),
    enabled: !!facilityId,
  })
export const useBudgets = (facilityId: string | undefined, year: number) =>
  useQuery({
    queryKey: queryKeys.budgets(facilityId ?? '', year),
    queryFn: () => api.fetchBudgets(facilityId!, year),
    enabled: !!facilityId,
  })

/** A mutation that refreshes everything that could have changed: a booking touches shifts, schedules and requests alike. */
function useAction<TVars, TResult>(fn: (vars: TVars) => Promise<TResult>) {
  const client = useQueryClient()
  return useMutation({
    mutationFn: fn,
    onSuccess: () => client.invalidateQueries(),
  })
}

export const useClaim = () => useAction((id: string) => api.claimShift(id))
export const useRequestShift = () =>
  useAction((v: { id: string; note?: string }) => api.requestShift(v.id, v.note))
export const useWithdrawRequest = () => useAction((id: string) => api.withdrawRequest(id))
export const useCancelBooking = () =>
  useAction((v: { id: string; reason: api.CancellationReason }) =>
    api.cancelBooking(v.id, v.reason),
  )
export const useCheckIn = () =>
  useAction((v: { id: string } & api.CheckPoint) => api.checkIn(v.id, v))
export const useCheckOut = () =>
  useAction((v: { id: string } & api.CheckPoint) => api.checkOut(v.id, v))
export const useSignOffs = (signed: boolean) =>
  useQuery({ queryKey: ['sign-off', signed], queryFn: () => api.fetchSignOffs(signed) })
export const useApproveSignOff = () =>
  useAction((v: { bookingId: string; body: api.SaveSignOff }) =>
    api.approveSignOff(v.bookingId, v.body),
  )
export const useSetFacilityGeofence = () =>
  useAction((v: { facility: api.Facility; meters: number }) =>
    api.setFacilityGeofence(v.facility, v.meters),
  )
export const useRateBooking = () =>
  useAction((v: { id: string; stars: number }) => api.rateBooking(v.id, v.stars))
export const useAddAvailability = () =>
  useAction((v: { clinicianId: string; body: unknown }) =>
    api.addAvailability(v.clinicianId, v.body),
  )
export const useRemoveAvailability = () =>
  useAction((v: { clinicianId: string; id: string }) => api.removeAvailability(v.clinicianId, v.id))
export const useCreateShift = () => useAction((body: api.SaveShift) => api.createShift(body))
export const useCreateShiftsBulk = () =>
  useAction((body: api.BulkCreateShift) => api.createShiftsBulk(body))
export const usePostShift = () => useAction((id: string) => api.postShift(id))
export const useCancelShift = () =>
  useAction((v: { id: string; reason: api.CancellationReason }) => api.cancelShift(v.id, v.reason))
export const useAddIncentive = () =>
  useAction((v: { id: string; amount: number; note: string }) =>
    api.addIncentive(v.id, v.amount, v.note),
  )
export const useAcceptRequest = () =>
  useAction((v: { shiftId: string; requestId: string }) =>
    api.acceptRequest(v.shiftId, v.requestId),
  )
export const useDeclineRequest = () =>
  useAction((v: { shiftId: string; requestId: string }) =>
    api.declineRequest(v.shiftId, v.requestId),
  )
export const useAddFavorite = () =>
  useAction((v: { facilityId: string; clinicianId: string }) =>
    api.addFavorite(v.facilityId, v.clinicianId),
  )
export const useRemoveFavorite = () =>
  useAction((v: { facilityId: string; clinicianId: string }) =>
    api.removeFavorite(v.facilityId, v.clinicianId),
  )
export const useRemoveBlock = () =>
  useAction((v: { facilityId: string; clinicianId: string }) =>
    api.removeBlock(v.facilityId, v.clinicianId),
  )
export const useUpdateNotificationSettings = () =>
  useAction((body: api.NotificationSettings) => api.updateNotificationSettings(body))
export const useSaveBaseline = () =>
  useAction((v: { facilityId: string; body: api.SaveBaseline }) =>
    api.saveBaseline(v.facilityId, v.body),
  )
export const useDeleteBaseline = () =>
  useAction((v: { facilityId: string; id: string }) => api.deleteBaseline(v.facilityId, v.id))
export const useSaveBudget = () =>
  useAction((v: { facilityId: string; body: api.SaveBudget }) =>
    api.saveBudget(v.facilityId, v.body),
  )
export const useDeleteBudget = () =>
  useAction((v: { facilityId: string; id: string }) => api.deleteBudget(v.facilityId, v.id))

export const useOnboarding = (clinicianId: string | undefined) =>
  useQuery({
    queryKey: ['onboarding', clinicianId ?? ''] as const,
    queryFn: () => api.fetchOnboarding(clinicianId!),
    enabled: !!clinicianId,
  })
export const useSaveOnboardingProfile = () =>
  useAction((v: { clinicianId: string; body: api.SaveOnboardingProfile }) =>
    api.saveOnboardingProfile(v.clinicianId, v.body),
  )
export const useCompleteOnboarding = () =>
  useAction((v: { clinicianId: string }) => api.completeOnboarding(v.clinicianId))
export const useUnitExperience = (clinicianId: string | undefined) =>
  useQuery({
    queryKey: ['unit-experience', clinicianId ?? ''] as const,
    queryFn: () => api.fetchUnitExperience(clinicianId!),
    enabled: !!clinicianId,
  })
export const useSaveUnitExperience = () =>
  useAction((v: { clinicianId: string; unitType: api.UnitType; years: number }) =>
    api.saveUnitExperience(v.clinicianId, v.unitType, v.years),
  )
export const useCredentialDocuments = (clinicianId: string | undefined) =>
  useQuery({
    queryKey: ['credential-documents', clinicianId ?? ''] as const,
    queryFn: () => api.fetchCredentialDocuments(clinicianId!),
    enabled: !!clinicianId,
  })
export const useUploadCredentialDocument = () =>
  useAction((v: { clinicianId: string; body: api.CreateCredentialDocument }) =>
    api.uploadCredentialDocument(v.clinicianId, v.body),
  )
export const useCredentialReview = (status: api.CredentialDocumentStatus) =>
  useQuery({
    queryKey: ['credential-review', status] as const,
    queryFn: () => api.fetchCredentialReview(status),
  })
export const useApproveCredentialDocument = () =>
  useAction((v: { documentId: string; expiresOn?: string }) =>
    api.approveCredentialDocument(v.documentId, v.expiresOn),
  )
export const useRejectCredentialDocument = () =>
  useAction((v: { documentId: string; reason: string }) =>
    api.rejectCredentialDocument(v.documentId, v.reason),
  )
export const useCredentialExpiry = (
  days: number,
  discipline: api.Discipline | undefined,
  page: api.PageParams,
) =>
  useQuery({
    queryKey: ['credential-expiry', days, discipline ?? '', page] as const,
    queryFn: () => api.fetchCredentialExpiry(days, discipline, page),
    placeholderData: keepPreviousData,
  })
export const useCredentialExpirySummary = (days: number, discipline?: api.Discipline) =>
  useQuery({
    queryKey: ['credential-expiry-summary', days, discipline ?? ''] as const,
    queryFn: () => api.fetchCredentialExpirySummary(days, discipline),
  })

export const useShiftMessages = (bookingId: string | undefined) =>
  useQuery({
    queryKey: ['shift-messages', bookingId ?? ''] as const,
    queryFn: () => api.fetchShiftMessages(bookingId!),
    enabled: !!bookingId,
    refetchInterval: demoFrozen() ? false : 20_000,
  })
export const useSendShiftMessage = () =>
  useAction((v: { bookingId: string; body: string }) => api.sendShiftMessage(v.bookingId, v.body))
export const useSaveFacilityUnit = () =>
  useAction(
    (v: { facilityId: string; unit: api.FacilityUnit; changes: Partial<api.SaveFacilityUnit> }) =>
      api.saveFacilityUnit(v.facilityId, v.unit, v.changes),
  )
export const useSetFacilityOrientationNote = () =>
  useAction((v: { facility: api.Facility; note: string }) =>
    api.setFacilityOrientationNote(v.facility, v.note),
  )
