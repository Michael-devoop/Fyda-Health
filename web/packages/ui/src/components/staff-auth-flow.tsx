import {
  GENERIC_LOGIN_ERROR,
  acceptStaffInvite,
  changeTemporaryPassword,
  completePasswordReset,
  isPasswordChangeRequired,
  loginWithPassword,
  requestPasswordReset,
  saveAuthSession,
  submitLoginCode,
  type AuthSession,
  type LoginChallenge,
} from "@fyda/auth"
import { ArrowLeft, Loader2 } from "lucide-react"
import { type FormEvent, type ReactNode, useState } from "react"
import { cn } from "../lib/utils"
import { Button } from "./button"
import { CardContent, CardFooter, CardHeader } from "./card"
import { Input } from "./input"
import {
  LoginBrand,
  LoginHeading,
  LoginShell,
  loginCodeInputClassName,
  loginErrorClassName,
  loginInputClassName,
  loginNoticeClassName,
  loginPrimaryButtonClassName,
  loginSecondaryButtonClassName,
} from "./login-shell"

export type StaffAuthLoginReason = "required" | "expired" | "idle" | "manual" | "locked"

export interface StaffAuthLabels {
  footerText: string
  brandAlt: string
  loginTitle: string
  loginButton: string
  signingIn: string
  phoneLabel: string
  phonePlaceholder: string
  passwordLabel: string
  passwordPlaceholder: string
  codeTitle: string
  codeDescription: (phoneNumber: string) => ReactNode
  codeLabel: string
  verifyButton: string
  verifying: string
  facilityLabel: string
  facilityPlaceholder: string
  facilityRequired: string
  back: string
  cancel: string
  forgotPasswordLink: string
  acceptInviteLink: string
  inviteTitle: string
  inviteDescription: string
  inviteCodeLabel: string
  inviteCodePlaceholder: string
  newPasswordLabel: string
  newPasswordPlaceholder: string
  confirmPasswordLabel: string
  confirmPasswordPlaceholder: string
  setPasswordButton: string
  settingPassword: string
  temporaryTitle: string
  temporaryDescription: string
  changePasswordButton: string
  changingPassword: string
  resetTitle: string
  resetDescription: string
  resetRequestButton: string
  sendingCode: string
  resetCodeTitle: string
  resetSentNotice: string
  resetCompleteButton: string
  completingReset: string
  passwordTooShort: string
  passwordMismatch: string
  inviteError: string
  temporaryError: string
  resetError: string
  inviteAcceptedNotice: string
  temporaryChangedNotice: string
  resetCompleteNotice: string
}

export type StaffAuthLabelOverrides = Partial<StaffAuthLabels>

const defaultLabels: StaffAuthLabels = {
  footerText: "Protected staff workspace",
  brandAlt: "Fyda Health",
  loginTitle: "Login",
  loginButton: "Login",
  signingIn: "Signing in",
  phoneLabel: "Phone number",
  phonePlaceholder: "09XXXXXXXX",
  passwordLabel: "Password",
  passwordPlaceholder: "Enter your password",
  codeTitle: "Verify your code",
  codeDescription: (phoneNumber) => (
    <>
      We sent a 6-digit verification code to{" "}
      <span className="font-medium text-[#1F3A52]">{phoneNumber}</span>.
    </>
  ),
  codeLabel: "Verification code",
  verifyButton: "Verify",
  verifying: "Verifying",
  facilityLabel: "Facility",
  facilityPlaceholder: "Select facility",
  facilityRequired: "Select a facility to continue.",
  back: "Back",
  cancel: "Cancel",
  forgotPasswordLink: "Forgot password?",
  acceptInviteLink: "Have an invite code?",
  inviteTitle: "Accept invitation",
  inviteDescription:
    "Enter the invite code from your SMS and choose a password.",
  inviteCodeLabel: "Invite code",
  inviteCodePlaceholder: "Enter invite code",
  newPasswordLabel: "New password",
  newPasswordPlaceholder: "At least 12 characters",
  confirmPasswordLabel: "Confirm password",
  confirmPasswordPlaceholder: "Re-enter password",
  setPasswordButton: "Set password",
  settingPassword: "Setting password",
  temporaryTitle: "Change temporary password",
  temporaryDescription:
    "Your temporary password must be changed before you can sign in.",
  changePasswordButton: "Change password",
  changingPassword: "Changing password",
  resetTitle: "Reset password",
  resetDescription:
    "Enter your phone number and we will send a verification code if an account exists.",
  resetRequestButton: "Send code",
  sendingCode: "Sending code",
  resetCodeTitle: "Enter reset code",
  resetSentNotice:
    "If an account exists for that phone number, a 6-digit code has been sent.",
  resetCompleteButton: "Reset password",
  completingReset: "Resetting password",
  passwordTooShort: "Password must be at least 12 characters.",
  passwordMismatch: "Passwords do not match.",
  inviteError: "Invitation could not be accepted. Check the details and try again.",
  temporaryError: "Temporary password could not be changed. Check the details and try again.",
  resetError: "The reset code or phone number is invalid or has expired.",
  inviteAcceptedNotice: "Invitation accepted. Sign in with your new password.",
  temporaryChangedNotice:
    "Temporary password changed. Sign in with your new password.",
  resetCompleteNotice: "Password reset complete. Sign in with your new password.",
}

type Step =
  | "credentials"
  | "code"
  | "change-temporary"
  | "accept-invite"
  | "request-reset"
  | "reset-code"

type BusyAction =
  | "credentials"
  | "code"
  | "temporary"
  | "invite"
  | "reset-request"
  | "reset-complete"

export interface StaffAuthFlowProps {
  reason?: StaffAuthLoginReason | undefined
  formId: string
  labels?: StaffAuthLabelOverrides | undefined
  reasonMessages?: Partial<Record<StaffAuthLoginReason, string>> | undefined
  onAuthenticated: (session: AuthSession) => void | Promise<void>
}

function validateNewPassword(
  password: string,
  confirmPassword: string,
  labels: StaffAuthLabels,
): string | null {
  if (password.length < 12) return labels.passwordTooShort
  if (password !== confirmPassword) return labels.passwordMismatch
  return null
}

export function StaffAuthFlow({
  reason,
  formId,
  labels: overrides,
  reasonMessages,
  onAuthenticated,
}: StaffAuthFlowProps) {
  const labels = { ...defaultLabels, ...overrides }
  const [step, setStep] = useState<Step>("credentials")
  const [phoneNumber, setPhoneNumber] = useState("")
  const [password, setPassword] = useState("")
  const [code, setCode] = useState("")
  const [inviteCode, setInviteCode] = useState("")
  const [newPassword, setNewPassword] = useState("")
  const [confirmPassword, setConfirmPassword] = useState("")
  const [temporaryPassword, setTemporaryPassword] = useState("")
  const [challenge, setChallenge] = useState<LoginChallenge | null>(null)
  const [selectedFacilityId, setSelectedFacilityId] = useState("")
  const [busy, setBusy] = useState<BusyAction | null>(null)
  const [error, setError] = useState<string | null>(null)
  const [notice, setNotice] = useState<string | null>(null)

  const busyNow = busy !== null
  const facilities = challenge?.facilities ?? []
  const requiresFacility =
    challenge?.requiresFacilitySelection === true || facilities.length > 1

  function clearSecrets() {
    setPassword("")
    setCode("")
    setInviteCode("")
    setNewPassword("")
    setConfirmPassword("")
    setTemporaryPassword("")
  }

  function returnToCredentials(nextNotice?: string) {
    setStep("credentials")
    setChallenge(null)
    setSelectedFacilityId("")
    clearSecrets()
    setError(null)
    setNotice(nextNotice ?? null)
  }

  function handleSecondaryClick() {
    setError(null)
    setNotice(null)
    if (step !== "credentials") {
      if (step === "reset-code") {
        setStep("request-reset")
        setCode("")
        setNewPassword("")
        setConfirmPassword("")
        return
      }
      returnToCredentials()
      return
    }
    setPhoneNumber("")
    setPassword("")
  }

  async function handleCredentials(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    setError(null)
    setNotice(null)
    if (!phoneNumber.trim() || !password) {
      setError(GENERIC_LOGIN_ERROR)
      return
    }

    setBusy("credentials")
    try {
      const nextChallenge = await loginWithPassword(phoneNumber, password)
      if (!nextChallenge?.challengeId) {
        setError(GENERIC_LOGIN_ERROR)
        return
      }
      setChallenge(nextChallenge)
      const available = nextChallenge.facilities ?? []
      setSelectedFacilityId(
        available.length === 1 ? (available[0]?.facilityId ?? "") : "",
      )
      setCode("")
      setStep("code")
    } catch (cause) {
      if (isPasswordChangeRequired(cause)) {
        setTemporaryPassword(password)
        setPassword("")
        setNewPassword("")
        setConfirmPassword("")
        setStep("change-temporary")
      } else {
        setError(GENERIC_LOGIN_ERROR)
      }
    } finally {
      setBusy(null)
    }
  }

  async function handleCode(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    setError(null)
    if (!challenge) {
      returnToCredentials()
      setError(GENERIC_LOGIN_ERROR)
      return
    }
    if (requiresFacility && !selectedFacilityId) {
      setError(labels.facilityRequired)
      return
    }
    if (!/^\d{6}$/.test(code)) {
      setError(GENERIC_LOGIN_ERROR)
      return
    }

    setBusy("code")
    let session: AuthSession
    try {
      const next = await submitLoginCode(
        challenge.challengeId,
        code,
        selectedFacilityId || undefined,
      )
      session = saveAuthSession(next)
    } catch {
      setError(GENERIC_LOGIN_ERROR)
      setBusy(null)
      return
    }
    try {
      await onAuthenticated(session)
    } finally {
      setBusy(null)
    }
  }

  async function handleTemporaryPassword(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    setError(null)
    const validation = validateNewPassword(
      newPassword,
      confirmPassword,
      labels,
    )
    if (validation) {
      setError(validation)
      return
    }

    setBusy("temporary")
    try {
      await changeTemporaryPassword({
        phoneNumber,
        temporaryPassword,
        newPassword,
      })
      returnToCredentials(labels.temporaryChangedNotice)
    } catch {
      setError(labels.temporaryError)
    } finally {
      setBusy(null)
    }
  }

  async function handleAcceptInvite(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    setError(null)
    if (!phoneNumber.trim() || !inviteCode.trim()) {
      setError(labels.inviteError)
      return
    }
    const validation = validateNewPassword(
      newPassword,
      confirmPassword,
      labels,
    )
    if (validation) {
      setError(validation)
      return
    }

    setBusy("invite")
    try {
      await acceptStaffInvite({
        phoneNumber,
        inviteCode,
        newPassword,
      })
      returnToCredentials(labels.inviteAcceptedNotice)
    } catch {
      setError(labels.inviteError)
    } finally {
      setBusy(null)
    }
  }

  async function handleRequestReset(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    setError(null)
    if (!phoneNumber.trim()) {
      setError(labels.resetError)
      return
    }

    setBusy("reset-request")
    try {
      const nextChallenge = await requestPasswordReset(phoneNumber)
      setChallenge(nextChallenge)
      setCode("")
      setNewPassword("")
      setConfirmPassword("")
      setStep("reset-code")
    } catch {
      setError(labels.resetError)
    } finally {
      setBusy(null)
    }
  }

  async function handleCompleteReset(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    setError(null)
    if (!/^\d{6}$/.test(code)) {
      setError(labels.resetError)
      return
    }
    const validation = validateNewPassword(
      newPassword,
      confirmPassword,
      labels,
    )
    if (validation) {
      setError(validation)
      return
    }

    setBusy("reset-complete")
    try {
      await completePasswordReset({
        challengeId: challenge?.challengeId ?? "",
        code,
        newPassword,
      })
      returnToCredentials(labels.resetCompleteNotice)
    } catch {
      setError(labels.resetError)
    } finally {
      setBusy(null)
    }
  }

  const primaryAction: BusyAction =
    step === "code"
      ? "code"
      : step === "change-temporary"
        ? "temporary"
        : step === "accept-invite"
          ? "invite"
          : step === "request-reset"
            ? "reset-request"
            : step === "reset-code"
              ? "reset-complete"
              : "credentials"

  const primaryContent =
    busy === primaryAction
      ? {
          credentials: labels.signingIn,
          code: labels.verifying,
          temporary: labels.changingPassword,
          invite: labels.settingPassword,
          "reset-request": labels.sendingCode,
          "reset-complete": labels.completingReset,
        }[primaryAction]
      : step === "code"
        ? labels.verifyButton
        : step === "change-temporary"
          ? labels.changePasswordButton
          : step === "accept-invite"
            ? labels.setPasswordButton
            : step === "request-reset"
              ? labels.resetRequestButton
              : step === "reset-code"
                ? labels.resetCompleteButton
                : labels.loginButton

  const title =
    step === "credentials"
      ? labels.loginTitle
      : step === "code"
        ? labels.codeTitle
        : step === "change-temporary"
          ? labels.temporaryTitle
          : step === "accept-invite"
            ? labels.inviteTitle
            : step === "request-reset"
              ? labels.resetTitle
              : labels.resetCodeTitle

  const description =
    step === "code"
      ? labels.codeDescription(phoneNumber.trim())
      : step === "change-temporary"
        ? labels.temporaryDescription
        : step === "accept-invite"
          ? labels.inviteDescription
          : step === "request-reset"
            ? labels.resetDescription
            : step === "reset-code"
              ? labels.resetSentNotice
              : undefined

  const reasonMessage =
    step === "credentials" && reason && reason !== "required"
      ? reasonMessages?.[reason]
      : undefined

  return (
    <LoginShell footerText={labels.footerText}>
      <CardHeader className="space-y-4 p-6 sm:p-8 sm:pb-6">
        <LoginBrand alt={labels.brandAlt} />
        <LoginHeading title={title} description={description} />
      </CardHeader>

      <CardContent className="space-y-4 px-6 pb-6 sm:px-8">
        {reasonMessage && !error && !notice ? (
          <p role="status" className={loginNoticeClassName}>
            {reasonMessage}
          </p>
        ) : null}
        {notice && !error ? (
          <p role="status" className={loginNoticeClassName}>
            {notice}
          </p>
        ) : null}

        {step === "credentials" ? (
          <form id={formId} className="space-y-4" onSubmit={handleCredentials}>
            <div className="space-y-1.5">
              <label
                htmlFor="phoneNumber"
                className="text-sm font-medium text-[#0F2740]"
              >
                {labels.phoneLabel}
              </label>
              <Input
                id="phoneNumber"
                name="phoneNumber"
                type="tel"
                autoComplete="username"
                placeholder={labels.phonePlaceholder}
                className={loginInputClassName}
                value={phoneNumber}
                onChange={(event) => setPhoneNumber(event.target.value)}
                disabled={busyNow}
              />
            </div>
            <div className="space-y-1.5">
              <label
                htmlFor="password"
                className="text-sm font-medium text-[#0F2740]"
              >
                {labels.passwordLabel}
              </label>
              <Input
                id="password"
                name="password"
                type="password"
                autoComplete="current-password"
                placeholder={labels.passwordPlaceholder}
                className={loginInputClassName}
                value={password}
                onChange={(event) => setPassword(event.target.value)}
                disabled={busyNow}
              />
            </div>
            {error ? (
              <p role="alert" className={loginErrorClassName}>
                {error}
              </p>
            ) : null}
            <div className="flex flex-wrap items-center justify-between gap-2 pt-1">
              <button
                type="button"
                className="text-xs font-medium text-[#0077CC] hover:underline disabled:opacity-50"
                onClick={() => {
                  setError(null)
                  setNotice(null)
                  setInviteCode("")
                  setNewPassword("")
                  setConfirmPassword("")
                  setStep("accept-invite")
                }}
                disabled={busyNow}
              >
                {labels.acceptInviteLink}
              </button>
              <button
                type="button"
                className="text-xs font-medium text-[#0077CC] hover:underline disabled:opacity-50"
                onClick={() => {
                  setError(null)
                  setNotice(null)
                  setStep("request-reset")
                }}
                disabled={busyNow}
              >
                {labels.forgotPasswordLink}
              </button>
            </div>
          </form>
        ) : null}

        {step === "code" ? (
          <form id={formId} className="space-y-4" onSubmit={handleCode}>
            {requiresFacility ? (
              <div className="space-y-1.5">
                <label
                  htmlFor="facility"
                  className="text-sm font-medium text-[#0F2740]"
                >
                  {labels.facilityLabel}
                </label>
                <select
                  id="facility"
                  name="facility"
                  className={cn(loginInputClassName, "w-full px-3 text-sm")}
                  value={selectedFacilityId}
                  onChange={(event) =>
                    setSelectedFacilityId(event.target.value)
                  }
                  disabled={busyNow}
                >
                  <option value="">{labels.facilityPlaceholder}</option>
                  {facilities.map((facility) => (
                    <option
                      key={facility.facilityId}
                      value={facility.facilityId}
                    >
                      {[facility.facilityName, facility.facilityType]
                        .filter(Boolean)
                        .join(" · ")}
                    </option>
                  ))}
                </select>
              </div>
            ) : null}
            <div className="space-y-1.5">
              <label
                htmlFor="verification-code"
                className="text-sm font-medium text-[#0F2740]"
              >
                {labels.codeLabel}
              </label>
              <Input
                id="verification-code"
                name="verification-code"
                inputMode="numeric"
                autoComplete="one-time-code"
                maxLength={6}
                placeholder="000000"
                className={loginCodeInputClassName}
                value={code}
                onChange={(event) =>
                  setCode(event.target.value.replace(/\D/g, "").slice(0, 6))
                }
                disabled={busyNow}
                autoFocus
              />
            </div>
            {error ? (
              <p role="alert" className={loginErrorClassName}>
                {error}
              </p>
            ) : null}
          </form>
        ) : null}

        {step === "change-temporary" ? (
          <form
            id={formId}
            className="space-y-4"
            onSubmit={handleTemporaryPassword}
          >
            <NewPasswordFields
              labels={labels}
              newPassword={newPassword}
              confirmPassword={confirmPassword}
              onNewPasswordChange={setNewPassword}
              onConfirmPasswordChange={setConfirmPassword}
              disabled={busyNow}
            />
            {error ? (
              <p role="alert" className={loginErrorClassName}>
                {error}
              </p>
            ) : null}
          </form>
        ) : null}

        {step === "accept-invite" ? (
          <form
            id={formId}
            className="space-y-4"
            onSubmit={handleAcceptInvite}
          >
            <div className="space-y-1.5">
              <label
                htmlFor="phoneNumber"
                className="text-sm font-medium text-[#0F2740]"
              >
                {labels.phoneLabel}
              </label>
              <Input
                id="phoneNumber"
                name="phoneNumber"
                type="tel"
                autoComplete="username"
                placeholder={labels.phonePlaceholder}
                className={loginInputClassName}
                value={phoneNumber}
                onChange={(event) => setPhoneNumber(event.target.value)}
                disabled={busyNow}
              />
            </div>
            <div className="space-y-1.5">
              <label
                htmlFor="inviteCode"
                className="text-sm font-medium text-[#0F2740]"
              >
                {labels.inviteCodeLabel}
              </label>
              <Input
                id="inviteCode"
                name="inviteCode"
                autoComplete="off"
                placeholder={labels.inviteCodePlaceholder}
                className={loginInputClassName}
                value={inviteCode}
                onChange={(event) => setInviteCode(event.target.value)}
                disabled={busyNow}
              />
            </div>
            <NewPasswordFields
              labels={labels}
              newPassword={newPassword}
              confirmPassword={confirmPassword}
              onNewPasswordChange={setNewPassword}
              onConfirmPasswordChange={setConfirmPassword}
              disabled={busyNow}
            />
            {error ? (
              <p role="alert" className={loginErrorClassName}>
                {error}
              </p>
            ) : null}
          </form>
        ) : null}

        {step === "request-reset" ? (
          <form
            id={formId}
            className="space-y-4"
            onSubmit={handleRequestReset}
          >
            <div className="space-y-1.5">
              <label
                htmlFor="phoneNumber"
                className="text-sm font-medium text-[#0F2740]"
              >
                {labels.phoneLabel}
              </label>
              <Input
                id="phoneNumber"
                name="phoneNumber"
                type="tel"
                autoComplete="username"
                placeholder={labels.phonePlaceholder}
                className={loginInputClassName}
                value={phoneNumber}
                onChange={(event) => setPhoneNumber(event.target.value)}
                disabled={busyNow}
              />
            </div>
            {error ? (
              <p role="alert" className={loginErrorClassName}>
                {error}
              </p>
            ) : null}
          </form>
        ) : null}

        {step === "reset-code" ? (
          <form
            id={formId}
            className="space-y-4"
            onSubmit={handleCompleteReset}
          >
            <div className="space-y-1.5">
              <label
                htmlFor="verification-code"
                className="text-sm font-medium text-[#0F2740]"
              >
                {labels.codeLabel}
              </label>
              <Input
                id="verification-code"
                name="verification-code"
                inputMode="numeric"
                autoComplete="one-time-code"
                maxLength={6}
                placeholder="000000"
                className={loginCodeInputClassName}
                value={code}
                onChange={(event) =>
                  setCode(event.target.value.replace(/\D/g, "").slice(0, 6))
                }
                disabled={busyNow}
                autoFocus
              />
            </div>
            <NewPasswordFields
              labels={labels}
              newPassword={newPassword}
              confirmPassword={confirmPassword}
              onNewPasswordChange={setNewPassword}
              onConfirmPasswordChange={setConfirmPassword}
              disabled={busyNow}
            />
            {error ? (
              <p role="alert" className={loginErrorClassName}>
                {error}
              </p>
            ) : null}
          </form>
        ) : null}
      </CardContent>

      <CardFooter className="flex items-center gap-3 px-6 pt-0 pb-6 sm:px-8 sm:pb-8">
        <Button
          type="button"
          variant="outline"
          size="lg"
          className={cn(loginSecondaryButtonClassName, "flex-1")}
          onClick={handleSecondaryClick}
          disabled={busyNow}
        >
          {step !== "credentials" ? (
            <>
              <ArrowLeft aria-hidden="true" />
              {labels.back}
            </>
          ) : (
            labels.cancel
          )}
        </Button>
        <Button
          type="submit"
          form={formId}
          size="lg"
          className={cn(loginPrimaryButtonClassName, "flex-1")}
          disabled={busyNow}
        >
          {busy === primaryAction ? (
            <Loader2 aria-hidden="true" className="animate-spin" />
          ) : null}
          {primaryContent}
        </Button>
      </CardFooter>
    </LoginShell>
  )
}

function NewPasswordFields({
  labels,
  newPassword,
  confirmPassword,
  onNewPasswordChange,
  onConfirmPasswordChange,
  disabled,
}: {
  labels: StaffAuthLabels
  newPassword: string
  confirmPassword: string
  onNewPasswordChange: (value: string) => void
  onConfirmPasswordChange: (value: string) => void
  disabled: boolean
}) {
  return (
    <>
      <div className="space-y-1.5">
        <label
          htmlFor="newPassword"
          className="text-sm font-medium text-[#0F2740]"
        >
          {labels.newPasswordLabel}
        </label>
        <Input
          id="newPassword"
          name="newPassword"
          type="password"
          autoComplete="new-password"
          placeholder={labels.newPasswordPlaceholder}
          className={loginInputClassName}
          value={newPassword}
          onChange={(event) => onNewPasswordChange(event.target.value)}
          disabled={disabled}
        />
      </div>
      <div className="space-y-1.5">
        <label
          htmlFor="confirmPassword"
          className="text-sm font-medium text-[#0F2740]"
        >
          {labels.confirmPasswordLabel}
        </label>
        <Input
          id="confirmPassword"
          name="confirmPassword"
          type="password"
          autoComplete="new-password"
          placeholder={labels.confirmPasswordPlaceholder}
          className={loginInputClassName}
          value={confirmPassword}
          onChange={(event) => onConfirmPasswordChange(event.target.value)}
          disabled={disabled}
        />
      </div>
    </>
  )
}
