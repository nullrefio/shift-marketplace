import { lazy } from 'react'
import { Route, Routes } from 'react-router-dom'
import { Layout } from './components/Layout'
import { RequirePermission } from './auth/RequirePermission'

const Home = lazy(() => import('./pages/Home'))
const Login = lazy(() => import('./pages/Login'))
const ShiftsForMe = lazy(() => import('./pages/ShiftsForMe'))
const ShiftDetail = lazy(() => import('./pages/ShiftDetail'))
const MySchedule = lazy(() => import('./pages/MySchedule'))
const MyFacilities = lazy(() => import('./pages/MyFacilities'))
const Earnings = lazy(() => import('./pages/Earnings'))
const Availability = lazy(() => import('./pages/Availability'))
const PostShifts = lazy(() => import('./pages/PostShifts'))
const FillBoard = lazy(() => import('./pages/FillBoard'))
const ShiftRequests = lazy(() => import('./pages/ShiftRequests'))
const Preferences = lazy(() => import('./pages/Preferences'))
const Overview = lazy(() => import('./pages/ExecutiveOverview'))
const Operations = lazy(() => import('./pages/Overview'))
const EligibilityExplain = lazy(() => import('./pages/EligibilityExplain'))
const Notifications = lazy(() => import('./pages/Notifications'))
const Messages = lazy(() => import('./pages/Messages'))
const PhonePreview = lazy(() => import('./pages/PhonePreview'))
const TextMessages = lazy(() => import('./pages/TextMessages'))
const MessageTemplates = lazy(() => import('./pages/MessageTemplates'))
const FloatPool = lazy(() => import('./pages/FloatPool'))
const EscalationSettings = lazy(() => import('./pages/EscalationSettings'))
const ShortLink = lazy(() => import('./pages/ShortLink'))
const Value = lazy(() => import('./pages/Value'))
const FacilityAdmin = lazy(() => import('./pages/FacilityAdmin'))
const BusinessReview = lazy(() => import('./pages/BusinessReview'))
const Compliance = lazy(() => import('./pages/Compliance'))
const SignOff = lazy(() => import('./pages/SignOff'))
const AuditLog = lazy(() => import('./pages/AuditLog'))
const Onboarding = lazy(() => import('./pages/Onboarding'))
const MyCredentials = lazy(() => import('./pages/MyCredentials'))
const CredentialReview = lazy(() => import('./pages/CredentialReview'))
const CredentialExpiry = lazy(() => import('./pages/CredentialExpiry'))
const Demo = lazy(() => import('./pages/Demo'))
const WatchDemo = lazy(() => import('./pages/WatchDemo'))
const NotFound = lazy(() => import('./pages/NotFound'))

export default function App() {
  return (
    <Routes>
      <Route element={<Layout />}>
        <Route path="/" element={<Home />} />
        <Route path="/login" element={<Login />} />
        <Route path="/demo" element={<Demo />} />
        <Route path="/video" element={<WatchDemo />} />
        <Route
          path="/shifts"
          element={
            <RequirePermission any={['ShiftClaim']}>
              <ShiftsForMe />
            </RequirePermission>
          }
        />
        <Route
          path="/shifts/:id"
          element={
            <RequirePermission any={['ShiftClaim']}>
              <ShiftDetail />
            </RequirePermission>
          }
        />
        <Route
          path="/schedule"
          element={
            <RequirePermission any={['ShiftClaim']}>
              <MySchedule />
            </RequirePermission>
          }
        />
        <Route
          path="/my-facilities"
          element={
            <RequirePermission any={['ShiftClaim']}>
              <MyFacilities />
            </RequirePermission>
          }
        />
        <Route
          path="/onboarding"
          element={
            <RequirePermission any={['ShiftClaim']}>
              <Onboarding />
            </RequirePermission>
          }
        />
        <Route
          path="/credentials"
          element={
            <RequirePermission any={['ShiftClaim']}>
              <MyCredentials />
            </RequirePermission>
          }
        />
        <Route
          path="/credentials/review"
          element={
            <RequirePermission any={['ClinicianManage']}>
              <CredentialReview />
            </RequirePermission>
          }
        />
        <Route
          path="/credentials/expiring"
          element={
            <RequirePermission any={['ClinicianView']}>
              <CredentialExpiry />
            </RequirePermission>
          }
        />
        <Route
          path="/earnings"
          element={
            <RequirePermission any={['ShiftClaim']}>
              <Earnings />
            </RequirePermission>
          }
        />
        <Route
          path="/availability"
          element={
            <RequirePermission any={['ShiftClaim']}>
              <Availability />
            </RequirePermission>
          }
        />
        <Route
          path="/post"
          element={
            <RequirePermission any={['ShiftPost']}>
              <PostShifts />
            </RequirePermission>
          }
        />
        <Route
          path="/board"
          element={
            <RequirePermission any={['ShiftPost']}>
              <FillBoard />
            </RequirePermission>
          }
        />
        <Route
          path="/board/:id"
          element={
            <RequirePermission any={['RequestReview']}>
              <ShiftRequests />
            </RequirePermission>
          }
        />
        <Route
          path="/preferences"
          element={
            <RequirePermission any={['FavoriteManage']}>
              <Preferences />
            </RequirePermission>
          }
        />
        <Route
          path="/overview"
          element={
            <RequirePermission any={['MarginView']}>
              <Overview />
            </RequirePermission>
          }
        />
        <Route
          path="/ops"
          element={
            <RequirePermission any={['ReportView']}>
              <Operations />
            </RequirePermission>
          }
        />
        <Route
          path="/value"
          element={
            <RequirePermission any={['ValueView']}>
              <Value />
            </RequirePermission>
          }
        />
        <Route
          path="/reports/business-review"
          element={
            <RequirePermission any={['BusinessReviewView']}>
              <BusinessReview />
            </RequirePermission>
          }
        />
        <Route
          path="/reports/business-review/:facilityId/:month"
          element={
            <RequirePermission any={['BusinessReviewView']}>
              <BusinessReview />
            </RequirePermission>
          }
        />
        <Route
          path="/compliance"
          element={
            <RequirePermission any={['ComplianceExport']}>
              <Compliance />
            </RequirePermission>
          }
        />
        <Route
          path="/audit"
          element={
            <RequirePermission any={['AuditView']}>
              <AuditLog />
            </RequirePermission>
          }
        />
        <Route
          path="/sign-off"
          element={
            <RequirePermission any={['ShiftPost']}>
              <SignOff />
            </RequirePermission>
          }
        />
        <Route
          path="/facilities"
          element={
            <RequirePermission any={['BaselineManage']}>
              <FacilityAdmin />
            </RequirePermission>
          }
        />
        <Route
          path="/eligibility"
          element={
            <RequirePermission any={['EligibilityExplain']}>
              <EligibilityExplain />
            </RequirePermission>
          }
        />
        <Route
          path="/messages"
          element={
            <RequirePermission any={['ShiftClaim']}>
              <Messages />
            </RequirePermission>
          }
        />
        <Route
          path="/phone"
          element={
            <RequirePermission any={['PhonePreview']} demo>
              <PhonePreview />
            </RequirePermission>
          }
        />
        <Route
          path="/text-messages"
          element={
            <RequirePermission any={['ShiftClaim']}>
              <TextMessages />
            </RequirePermission>
          }
        />
        <Route
          path="/settings/messages"
          element={
            <RequirePermission any={['MessageTemplateManage']}>
              <MessageTemplates />
            </RequirePermission>
          }
        />
        <Route
          path="/settings/escalation"
          element={
            <RequirePermission any={['EscalationManage']}>
              <EscalationSettings />
            </RequirePermission>
          }
        />
        <Route
          path="/float-pool"
          element={
            <RequirePermission any={['FloatPoolManage']}>
              <FloatPool />
            </RequirePermission>
          }
        />
        <Route
          path="/s/:code"
          element={
            <RequirePermission any={['ShiftClaim', 'ShiftView']}>
              <ShortLink />
            </RequirePermission>
          }
        />
        <Route
          path="/notifications"
          element={
            <RequirePermission any={['NotificationLogView']}>
              <Notifications />
            </RequirePermission>
          }
        />
        <Route path="*" element={<NotFound />} />
      </Route>
    </Routes>
  )
}
