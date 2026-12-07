import { useEffect, useMemo, useState } from 'react'
import { GALLERY_CATEGORIES, GALLERY_ITEMS } from '../data/gameData'
import { PlayIcon } from './Icons'

export function GallerySection({ onWatchTrailer, onModalChange }) {
  const [selectedCategory, setSelectedCategory] = useState('Todas')
  const [lightboxIndex, setLightboxIndex] = useState(-1)

  const filteredItems = useMemo(() => {
    if (selectedCategory === 'Todas') return GALLERY_ITEMS
    return GALLERY_ITEMS.filter((item) => item.category === selectedCategory)
  }, [selectedCategory])

  useEffect(() => {
    onModalChange?.(lightboxIndex >= 0)
  }, [lightboxIndex, onModalChange])

  useEffect(() => {
    if (lightboxIndex < 0) return undefined
    const onKeyDown = (e) => {
      if (e.key === 'Escape') {
        setLightboxIndex(-1)
      } else if (e.key === 'ArrowRight') {
        e.stopPropagation()
        setLightboxIndex((prev) => (prev + 1) % filteredItems.length)
      } else if (e.key === 'ArrowLeft') {
        e.stopPropagation()
        setLightboxIndex((prev) => (prev - 1 + filteredItems.length) % filteredItems.length)
      }
    }
    window.addEventListener('keydown', onKeyDown)
    return () => window.removeEventListener('keydown', onKeyDown)
  }, [lightboxIndex, filteredItems.length])

  const activeItem = lightboxIndex >= 0 ? filteredItems[lightboxIndex] : null

  return (
    <section id="galeria" className="slide-inner section--earth">
      <div className="container">
        <div className="section-header section-header--center" style={{ marginBottom: '1.25rem' }}>
          <span className="eyebrow">Diapositiva 07 · Galería oficial</span>
          <h2 className="section-title">
            Capturas reales de <span>Pucarani en Unity 6</span>
          </h2>
          <p className="section-lead">
            Explora escenarios, bicicletas, pantalla dividida y retratos individuales de cada personaje.
          </p>
        </div>

        <div className="gallery-filters" role="tablist" aria-label="Categorías de la galería">
          {GALLERY_CATEGORIES.map((category) => {
            const active = category === selectedCategory
            return (
              <button
                key={category}
                type="button"
                role="tab"
                aria-selected={active}
                className={`filter-btn ${active ? 'filter-btn--active' : ''}`}
                onClick={() => {
                  setSelectedCategory(category)
                  setLightboxIndex(-1)
                }}
              >
                {category}
              </button>
            )
          })}
        </div>

        <div className="gallery-grid">
          {filteredItems.map((item, idx) => (
            <button
              key={item.id}
              type="button"
              className={`gallery-item ${item.portrait ? 'gallery-item--portrait' : ''}`}
              onClick={() => setLightboxIndex(idx)}
              aria-label={`Ampliar captura: ${item.title}`}
            >
              <img src={item.image} alt={item.title} />
              <div className="gallery-item__overlay">
                <span className="gallery-item__cat">{item.category}</span>
                <h3 className="gallery-item__title">{item.title}</h3>
              </div>
            </button>
          ))}
        </div>

        <div className="gallery-video-banner">
          <p>
            <strong>Tráiler gameplay disponible:</strong> pasa a la siguiente diapositiva para ver el video oficial de 60 segundos grabado dentro del juego.
          </p>
          <button type="button" className="btn btn--secondary" onClick={onWatchTrailer}>
            <PlayIcon size={16} />
            Ver tráiler oficial
          </button>
        </div>
      </div>

      {activeItem && (
        <div
          className="modal-backdrop"
          role="dialog"
          aria-modal="true"
          aria-labelledby="lightbox-title"
          onClick={() => setLightboxIndex(-1)}
        >
          <div className="modal-panel" onClick={(e) => e.stopPropagation()}>
            <button
              type="button"
              className="modal-close"
              aria-label="Cerrar imagen ampliada"
              onClick={() => setLightboxIndex(-1)}
            >
              ×
            </button>

            <img
              src={activeItem.image}
              alt={activeItem.title}
              className="lightbox-img"
            />

            <div className="lightbox-bar">
              <div>
                <span className="gallery-item__cat">{activeItem.category}</span>
                <h3 id="lightbox-title">{activeItem.title}</h3>
                <p>{activeItem.caption}</p>
              </div>

              <div className="modal-nav-btns">
                <button
                  type="button"
                  className="btn btn--ghost"
                  onClick={() =>
                    setLightboxIndex((prev) => (prev - 1 + filteredItems.length) % filteredItems.length)
                  }
                >
                  Anterior
                </button>
                <button
                  type="button"
                  className="btn btn--ghost"
                  onClick={() => setLightboxIndex((prev) => (prev + 1) % filteredItems.length)}
                >
                  Siguiente
                </button>
              </div>
            </div>
          </div>
        </div>
      )}
    </section>
  )
}
