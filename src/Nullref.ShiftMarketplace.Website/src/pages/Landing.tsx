import { Link } from 'react-router-dom'
import { DEMO_ENTRY } from '../lib/demoAccounts'

const AUDIENCES = [
  {
    title: 'Agency owners',
    lead: 'Know what every shift earns.',
    points: [
      'Revenue, margin and missed revenue, by facility and by week',
      'Time to fill and fill rate, so a slow facility shows up before the client says so',
      'A forecast of the weeks ahead, and the incentive worth offering on a hard shift',
    ],
  },
  {
    title: 'Facilities',
    lead: 'Post in a minute, fill from your own people first.',
    points: [
      'Your own float pool is offered a shift before the agency is',
      'Savings against agency and overtime rates, and spend against budget',
      'A monthly business review and a compliance export, ready to send',
    ],
  },
  {
    title: 'Clinicians',
    lead: 'Shifts that fit your life.',
    points: [
      'Only shifts you are credentialed for, close to home, on a list or a map',
      'Reply YES to a text to book, or claim from the app',
      'Earnings at a glance, instant pay, shift swaps, and check-in from your phone',
    ],
  },
]

const SECTIONS = [
  {
    id: 'fill',
    title: 'Fill faster',
    sub: 'An open shift does not wait for someone to pick up the phone.',
    items: [
      [
        'Escalation that runs itself',
        'Favourites first, then the float pool, then every eligible clinician, then a wider radius and an incentive, on a schedule each facility sets.',
      ],
      [
        'Float pool first',
        'A facility’s own people see its shifts before the agency does, and the fee for using them is a visible line.',
      ],
      [
        'Recommended incentives',
        'When a shift is hard to fill, the suggested incentive comes from what similar shifts took, with the figures behind it.',
      ],
      [
        'Offers by text and email',
        'Clinicians are told by the channel they chose, within quiet hours and daily limits, and one reply books the shift.',
      ],
    ],
  },
  {
    id: 'compliant',
    title: 'Stay compliant',
    sub: 'Nobody is offered a shift they should not work.',
    items: [
      [
        'Credentials checked on the shift date',
        'Licences, certifications and exclusion checks must hold on the day of the shift, not only today.',
      ],
      [
        'Expiry radar',
        'See who is about to lapse at 30, 60 and 90 days, and which booked shifts that puts at risk.',
      ],
      [
        'Audit log',
        'Every posting, booking, cancellation and sign-off is recorded with who did it and when.',
      ],
      [
        'Compliance export',
        'Hand a facility the credentials each clinician held on each shift date, as a file.',
      ],
    ],
  },
  {
    id: 'value',
    title: 'Prove the value',
    sub: 'The numbers a client asks for are already on the screen.',
    items: [
      [
        'Executive dashboard',
        'Revenue, margin, fill rate, time to fill and missed revenue, with the trend behind each.',
      ],
      [
        'Savings',
        'What a facility saved against agency and overtime rates, shown with the baseline it was measured against.',
      ],
      [
        'Business review',
        'A monthly review for each facility, on the page, by email and as a PDF.',
      ],
    ],
  },
  {
    id: 'day',
    title: 'The shift day',
    sub: 'From the parking lot to the paycheck.',
    items: [
      [
        'Arrival details',
        'Where to park, where to go, who to ask for, and an orientation note on a first shift.',
      ],
      [
        'Messaging',
        'Clinician and facility talk about the shift in one thread, with a text or email when a message arrives.',
      ],
      [
        'Geofenced check-in',
        'Check-in notes how far from the facility the clinician was and asks before accepting an outside check-in.',
      ],
      [
        'Sign-off',
        'The facility confirms the hours, or adjusts them with a reason, and the shift moves on to payroll.',
      ],
    ],
  },
]

const STEPS = [
  {
    title: 'A facility posts an open shift',
    body: 'Date, time, unit, rate and requirements, entered once. No calls, no group texts.',
  },
  {
    title: 'The right people hear first',
    body: 'Favourites and the float pool, then every clinician who is credentialed, free and within their travel radius, by app, text or email.',
  },
  {
    title: 'One of them takes it',
    body: 'In request mode the facility picks from ranked requests. In instant-book mode the first eligible claim wins. Replying YES to a text books it.',
  },
  {
    title: 'The shift is worked and paid',
    body: 'Check-in, sign-off and instant pay follow. If someone cancels, the shift reopens and is offered again straight away.',
  },
]

export default function Landing() {
  return (
    <div className="lp">
      <section className="lp-hero" aria-labelledby="lp-title">
        <p className="lp-eyebrow">Per diem staffing, run as a marketplace</p>
        <h1 id="lp-title">
          Fill every shift.
          <span className="lp-accent"> See every dollar.</span>
        </h1>
        <p className="lp-lede">
          A per diem marketplace for nurses and therapists: facilities post, credentialed clinicians
          nearby claim by app or text, and you see revenue, margin and savings in real time.
        </p>
        <div className="row lp-cta">
          <Link to={DEMO_ENTRY} className="btn btn-primary btn-lg">
            Try the live demo
          </Link>
          <Link to="/video" className="btn btn-lg">
            Watch the demo video
          </Link>
          <a href="#audiences" className="btn btn-lg">
            See who it is for
          </a>
        </div>
      </section>

      <section id="audiences" className="lp-section" aria-labelledby="audiences-title">
        <h2 id="audiences-title">Built for everyone in the shift</h2>
        <div className="lp-grid">
          {AUDIENCES.map((a) => (
            <article key={a.title} className="lp-card">
              <h3>{a.title}</h3>
              <p>
                <strong>{a.lead}</strong>
              </p>
              <ul>
                {a.points.map((p) => (
                  <li key={p}>{p}</li>
                ))}
              </ul>
            </article>
          ))}
        </div>
      </section>

      <section id="how" className="lp-section" aria-labelledby="how-title">
        <h2 id="how-title">How a shift gets filled</h2>
        <ol className="lp-steps">
          {STEPS.map((s) => (
            <li key={s.title}>
              <h3>{s.title}</h3>
              <p>{s.body}</p>
            </li>
          ))}
        </ol>
      </section>

      {SECTIONS.map((section) => (
        <section
          key={section.id}
          id={section.id === 'value' ? 'value' : section.id}
          className="lp-section"
          aria-labelledby={`${section.id}-title`}
        >
          <h2 id={`${section.id}-title`}>{section.title}</h2>
          <p className="lp-sub">{section.sub}</p>
          <dl className={section.items.length === 4 ? 'lp-details lp-details-row' : 'lp-details'}>
            {section.items.map(([term, text]) => (
              <div key={term}>
                <dt>{term}</dt>
                <dd>{text}</dd>
              </div>
            ))}
          </dl>
        </section>
      ))}

      <section className="lp-section lp-final" aria-labelledby="final-title">
        <h2 id="final-title">See it with your own eyes</h2>
        <p className="lp-sub">
          Sign in as the agency admin and look at the dashboard, as a facility manager and post a
          shift, or as a clinician and take one.
        </p>
        <Link to={DEMO_ENTRY} className="btn btn-primary btn-lg">
          Open the demo
        </Link>
      </section>
    </div>
  )
}
