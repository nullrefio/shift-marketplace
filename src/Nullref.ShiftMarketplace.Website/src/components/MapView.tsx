import { useEffect, useRef } from 'react'
import L from 'leaflet'
import 'leaflet/dist/leaflet.css'
import { legendTones, PIN_LABELS, type MapPin } from '../lib/mapPins'

export interface MapRing {
  lat: number
  lng: number
  meters: number
}

interface Props {
  label: string
  pins: MapPin[]
  ring?: MapRing
  height?: number
}

function popup(pin: MapPin): HTMLElement {
  const box = document.createElement('div')
  const title = document.createElement('strong')
  title.textContent = pin.title
  box.appendChild(title)
  for (const line of pin.lines) {
    const p = document.createElement('div')
    p.textContent = line
    box.appendChild(p)
  }
  if (pin.href) {
    const a = document.createElement('a')
    a.href = pin.href
    a.textContent = 'Open the shift'
    box.appendChild(a)
  }
  return box
}

/** Pins on an OpenStreetMap base. Built with Leaflet's imperative API; popup text is set with textContent only. */
export default function MapView({ label, pins, ring, height = 420 }: Props) {
  const el = useRef<HTMLDivElement>(null)
  const map = useRef<L.Map | null>(null)
  const layer = useRef<L.FeatureGroup | null>(null)

  useEffect(() => {
    if (!el.current) return
    const m = L.map(el.current, {
      scrollWheelZoom: false,
      zoomAnimation: false,
      fadeAnimation: false,
    })
    L.tileLayer('https://tile.openstreetmap.org/{z}/{x}/{y}.png', {
      maxZoom: 18,
      attribution: '&copy; <a href="https://www.openstreetmap.org/copyright">OpenStreetMap</a>',
    }).addTo(m)
    m.setView([39.5, -98.35], 4)
    map.current = m
    layer.current = L.featureGroup().addTo(m)
    return () => {
      m.remove()
      map.current = null
      layer.current = null
    }
  }, [])

  useEffect(() => {
    const m = map.current
    const group = layer.current
    if (!m || !group) return
    group.clearLayers()
    if (ring) {
      L.circle([ring.lat, ring.lng], {
        radius: ring.meters,
        className: 'map-ring',
        weight: 1.5,
        dashArray: '6 6',
        interactive: false,
      }).addTo(group)
    }
    for (const pin of pins) {
      L.circleMarker([pin.lat, pin.lng], {
        radius: pin.tone === 'home' ? 7 : 9,
        className: `map-pin map-pin-${pin.tone}`,
        weight: 2,
        fillOpacity: 1,
      })
        .bindPopup(popup(pin))
        .addTo(group)
    }
    const bounds = group.getBounds()
    if (bounds.isValid()) m.fitBounds(bounds, { padding: [24, 24], maxZoom: 13, animate: false })
  }, [pins, ring])

  const tones = legendTones(pins)
  return (
    <figure className="map-figure">
      <div
        ref={el}
        className="map-canvas"
        role="region"
        aria-label={label}
        style={{ height, width: '100%' }}
      />
      {tones.length > 0 && (
        <figcaption className="map-legend">
          {tones.map((t) => (
            <span key={t} className="map-legend-item">
              <span className={`map-dot map-pin-${t}`} aria-hidden="true" />
              {PIN_LABELS[t]}
            </span>
          ))}
          {ring && <span className="map-legend-item muted">Dashed line: your travel radius</span>}
        </figcaption>
      )}
    </figure>
  )
}
