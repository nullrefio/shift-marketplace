import { Link } from 'react-router-dom'
import { DemoVideo } from '../components/DemoVideo'
import { DEMO_ENTRY } from '../lib/demoAccounts'

/** The public walkthrough video page (`/video`). `/demo` is the one-click persona sign-in, a different page. */
export default function WatchDemo() {
  return (
    <article className="video-page stack">
      <h1>Watch the demo</h1>
      <p className="lp-lede">
        A narrated walkthrough of a shift from the facility posting it to the clinician claiming,
        working and getting paid for it, filmed on the live demonstration site.
      </p>
      <DemoVideo />
      <p className="muted">
        Everything in the video is demonstration data. Pay, billing and payroll are handled by
        Timesheets.
      </p>
      <div className="row">
        <Link to={DEMO_ENTRY} className="btn btn-primary">
          Try the live demo
        </Link>
        <Link to="/" className="btn">
          Back to the overview
        </Link>
      </div>
    </article>
  )
}
