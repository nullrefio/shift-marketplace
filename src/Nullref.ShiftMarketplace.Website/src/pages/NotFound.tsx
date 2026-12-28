import { Link } from 'react-router-dom'
import { Icon } from '../components/Icon'

export default function NotFound() {
  return (
    <section className="panel" aria-labelledby="not-found-title">
      <div className="empty-inline">
        <Icon name="bell" size={24} />
        <div>
          <h1 id="not-found-title" className="empty-title">
            Page not found
          </h1>
          <p>
            That address does not exist. <Link to="/">Go to the start page</Link>.
          </p>
        </div>
      </div>
    </section>
  )
}
