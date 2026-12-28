import { useRef, useState } from 'react'
import { Button, ErrorState, Field } from './ui'
import { StatusBadge } from './StatusBadge'
import { checkFile, credentialLabel, toBase64 } from '../lib/onboarding'
import { formatDate, humanize } from '../lib/format'
import { downloadCredentialDocument } from '../lib/api'
import type { CredentialDocument, Discipline } from '../lib/api'
import { useCredentialDocuments, useUploadCredentialDocument } from '../lib/queries'

const KINDS = [
  { value: 'StateLicense', label: 'State license' },
  { value: 'Certification', label: 'Certification' },
] as const
const CERTIFICATIONS = ['Bls', 'Acls', 'Pals', 'Nrp', 'Tncc'] as const
const DISCIPLINES: Discipline[] = [
  'RegisteredNurse',
  'LicensedPracticalNurse',
  'RespiratoryTherapist',
  'PhysicalTherapist',
]

/** Upload a photo or PDF of a license or certification, and see where each upload stands. Staff review it before it counts. */
export function CredentialUpload({
  clinicianId,
  discipline,
}: {
  clinicianId: string
  discipline?: Discipline
}) {
  const docs = useCredentialDocuments(clinicianId)
  const upload = useUploadCredentialDocument()
  const fileInput = useRef<HTMLInputElement>(null)
  const [kind, setKind] = useState<'StateLicense' | 'Certification'>('Certification')
  const [certification, setCertification] = useState<(typeof CERTIFICATIONS)[number]>('Bls')
  const [licenseDiscipline, setLicenseDiscipline] = useState<Discipline>(
    discipline && discipline !== 'Unknown' ? discipline : 'RegisteredNurse',
  )
  const [state, setState] = useState('')
  const [expiresOn, setExpiresOn] = useState('')
  const [file, setFile] = useState<File | null>(null)
  const [fileError, setFileError] = useState<string | null>(null)

  const ready =
    !!file && !fileError && expiresOn !== '' && (kind === 'Certification' || state.length === 2)

  const submit = async () => {
    if (!file) return
    const content = await toBase64(file)
    upload.mutate(
      {
        clinicianId,
        body: {
          credentialType: kind,
          certification: kind === 'Certification' ? certification : undefined,
          discipline: kind === 'StateLicense' ? licenseDiscipline : undefined,
          state: kind === 'StateLicense' ? state.toUpperCase() : undefined,
          expiresOn,
          fileName: file.name,
          contentBase64: content,
        },
      },
      {
        onSuccess: () => {
          setFile(null)
          setExpiresOn('')
          if (fileInput.current) fileInput.current.value = ''
        },
      },
    )
  }

  return (
    <>
      <section className="panel" aria-labelledby="upload-title">
        <div className="panel-head">
          <h2 id="upload-title">Upload a credential</h2>
        </div>
        <form
          className="panel-body stack"
          onSubmit={(e) => {
            e.preventDefault()
            if (ready) void submit()
          }}
        >
          <Field label="What is it?">
            {(id) => (
              <select id={id} value={kind} onChange={(e) => setKind(e.target.value as typeof kind)}>
                {KINDS.map((k) => (
                  <option key={k.value} value={k.value}>
                    {k.label}
                  </option>
                ))}
              </select>
            )}
          </Field>
          {kind === 'Certification' ? (
            <Field label="Which certification?">
              {(id) => (
                <select
                  id={id}
                  value={certification}
                  onChange={(e) => setCertification(e.target.value as typeof certification)}
                >
                  {CERTIFICATIONS.map((c) => (
                    <option key={c} value={c}>
                      {c.toUpperCase()}
                    </option>
                  ))}
                </select>
              )}
            </Field>
          ) : (
            <>
              <Field label="License for">
                {(id) => (
                  <select
                    id={id}
                    value={licenseDiscipline}
                    onChange={(e) => setLicenseDiscipline(e.target.value as Discipline)}
                  >
                    {DISCIPLINES.map((d) => (
                      <option key={d} value={d}>
                        {humanize(d)}
                      </option>
                    ))}
                  </select>
                )}
              </Field>
              <Field label="Issuing state" hint="Two letters, like TX.">
                {(id) => (
                  <input
                    id={id}
                    value={state}
                    maxLength={2}
                    onChange={(e) => setState(e.target.value.toUpperCase())}
                  />
                )}
              </Field>
            </>
          )}
          <Field label="Expiry date on the document">
            {(id) => (
              <input
                id={id}
                type="date"
                value={expiresOn}
                onChange={(e) => setExpiresOn(e.target.value)}
              />
            )}
          </Field>
          <Field label="File" hint="A PDF, PNG or JPEG, up to 5 MB.">
            {(id) => (
              <input
                id={id}
                ref={fileInput}
                type="file"
                accept=".pdf,.png,.jpg,.jpeg,application/pdf,image/png,image/jpeg"
                onChange={(e) => {
                  const chosen = e.target.files?.[0] ?? null
                  setFile(chosen)
                  setFileError(chosen ? checkFile(chosen) : null)
                }}
              />
            )}
          </Field>
          {fileError && (
            <p role="alert" className="field-error">
              {fileError}
            </p>
          )}
          {upload.isError && <ErrorState error={upload.error} />}
          <div className="row">
            <Button type="submit" variant="primary" busy={upload.isPending} disabled={!ready}>
              Upload for review
            </Button>
          </div>
        </form>
      </section>

      <section className="panel" aria-labelledby="uploads-title">
        <div className="panel-head">
          <h2 id="uploads-title">Your uploads</h2>
        </div>
        {docs.isError ? (
          <ErrorState error={docs.error} retry={() => void docs.refetch()} />
        ) : docs.isPending ? (
          <div className="panel-body muted">Loading...</div>
        ) : docs.data.length === 0 ? (
          <div className="panel-body muted">Nothing uploaded yet.</div>
        ) : (
          <ul className="doc-list">
            {docs.data.map((d) => (
              <DocumentRow key={d.documentId} doc={d} />
            ))}
          </ul>
        )}
      </section>
    </>
  )
}

function DocumentRow({ doc }: { doc: CredentialDocument }) {
  return (
    <li className="doc-row">
      <div>
        <strong>{credentialLabel(doc)}</strong>
        <div className="muted">
          {doc.fileName}
          {doc.expiresOn ? ` · expires ${formatDate(doc.expiresOn)}` : ''}
        </div>
        {doc.status === 'Rejected' && doc.rejectReason && (
          <div className="doc-reason">
            Turned down: {doc.rejectReason} Upload it again when fixed.
          </div>
        )}
      </div>
      <div className="row">
        <StatusBadge status={doc.status} />
        <Button
          className="btn-sm"
          onClick={() =>
            void downloadCredentialDocument(doc.clinicianId, doc.documentId, doc.fileName)
          }
        >
          Open
        </Button>
      </div>
    </li>
  )
}
