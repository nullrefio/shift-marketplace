import type { CredentialDocument, Onboarding } from './api'

/** Session flag: the clinician chose "Do this later", so sign-in does not send them back to the wizard. */
export const ONBOARDING_SKIPPED = 'onboarding-skipped'

export const MAX_FILE_BYTES = 5 * 1024 * 1024

export const STEP_TITLES: Record<string, string> = {
  profile: 'About you',
  units: 'Where you have worked',
  availability: 'When you can work',
  texts: 'Text messages',
  credentials: 'Licenses and certifications',
}

/** The step to open next: the first required one still to do, then the first optional one, then none. */
export function nextStep(steps: Onboarding['steps']): string | null {
  const open = steps.filter((s) => !s.done)
  return (open.find((s) => s.required) ?? open[0])?.key ?? null
}

/** Why a chosen file cannot be uploaded, or null when it can. The server checks the file's contents again. */
export function checkFile(file: { name: string; size: number }): string | null {
  if (file.size === 0) return 'That file is empty.'
  if (file.size > MAX_FILE_BYTES) return 'That file is larger than 5 MB.'
  if (!/\.(pdf|png|jpe?g)$/i.test(file.name)) return 'Choose a PDF, PNG or JPEG.'
  return null
}

/** The file as base64 text, without the data-URL prefix. */
export function toBase64(file: Blob): Promise<string> {
  return new Promise((resolve, reject) => {
    const reader = new FileReader()
    reader.onload = () => resolve(String(reader.result).split(',')[1] ?? '')
    reader.onerror = () => reject(new Error('That file could not be read.'))
    reader.readAsDataURL(file)
  })
}

type Named = Pick<CredentialDocument, 'credentialType' | 'certification' | 'state'>

/** `BLS certification`, `TX license`. */
export function credentialLabel(c: Named): string {
  if (c.credentialType === 'Certification' && c.certification)
    return `${c.certification.toUpperCase()} certification`
  if (c.credentialType === 'StateLicense' || c.credentialType === 'MultistateLicense')
    return `${c.state ?? ''} license`.trim()
  return 'Credential'
}

export type Urgency = 'expired' | 'soon' | 'later'

/** Expired, due within 30 days, or further out. */
export function urgency(daysLeft: number): Urgency {
  return daysLeft < 0 ? 'expired' : daysLeft <= 30 ? 'soon' : 'later'
}

export function daysLeftText(daysLeft: number): string {
  if (daysLeft < 0) return `Expired ${-daysLeft} day${daysLeft === -1 ? '' : 's'} ago`
  if (daysLeft === 0) return 'Expires today'
  return `${daysLeft} day${daysLeft === 1 ? '' : 's'} left`
}
