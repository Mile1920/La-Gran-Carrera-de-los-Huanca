import { HERO_DATA } from '../data/gameData'
import { CompassIcon, PlayIcon } from './Icons'

export function HeroSection({ onDiscoverGame, onWatchTrailer, onOpenGallery }) {
  return (
    <section id="inicio" className="hero-slide">
      <div className="hero__backdrop" aria-hidden="true">
        <img
          src={HERO_DATA.heroImage}
          alt={HERO_DATA.heroImageAlt}
          className="hero__image"
        />
      </div>
      <div className="hero__scrim" aria-hidden="true" />

      <div className="container hero__content">
        <div>
          <span className="hero__badge">{HERO_DATA.badge}</span>
          <h1 className="hero__title">{HERO_DATA.title}</h1>
          <p className="hero__subtitle">{HERO_DATA.subtitle}</p>
          <p className="hero__tagline">{HERO_DATA.tagline}</p>

          <div className="hero__cta-group">
            <button type="button" className="btn btn--primary" onClick={onDiscoverGame}>
              <CompassIcon />
              DESCUBRIR EL JUEGO
            </button>
            <button type="button" className="btn btn--secondary" onClick={onWatchTrailer}>
              <PlayIcon size={18} />
              VER TRÁILER
            </button>
          </div>

          <div className="hero__chips" aria-label="Características clave">
            {HERO_DATA.chips.map((chip) => (
              <span key={chip.label} className="hero__chip">
                {chip.label}: <strong>{chip.value}</strong>
              </span>
            ))}
          </div>
        </div>

        <aside className="hero__preview-card" aria-label="Vista en vivo del motor Unity">
          <div className="hero__preview-frame">
            <img src={HERO_DATA.previewImage} alt={HERO_DATA.previewAlt} />
            <span className="hero__preview-tag">Captura Real · Unity 6</span>
          </div>
          <div className="hero__preview-meta">
            <p>
              Escenario oficial de Pucarani con iluminación andina, personajes individuales 3D y circuito hacia el Cerro El Calvario.
            </p>
            <button type="button" className="btn btn--ghost" onClick={onOpenGallery}>
              Galería
            </button>
          </div>
        </aside>
      </div>
    </section>
  )
}
