import { SLIDES } from '../data/gameData'

export function Footer({ onSelectSlide }) {
  return (
    <footer className="footer">
      <div className="container">
        <div className="footer__grid">
          <div>
            <h2 className="footer__brand">
              La Bicicleta de los Huancas: La Gran Carrera
            </h2>
            <p className="footer__desc">
              Videojuego 3D estilizado de aventura, festividad andina, personalización mecánica y competencia en pantalla dividida ambientado en Pucarani, Bolivia.
            </p>
          </div>

          <div>
            <h3 className="footer__heading">Diapositivas</h3>
            <ul className="footer__links">
              {SLIDES.map((slide, idx) => (
                <li key={slide.id}>
                  <button type="button" onClick={() => onSelectSlide(idx)}>
                    {slide.navLabel}
                  </button>
                </li>
              ))}
            </ul>
          </div>

          <div>
            <h3 className="footer__heading">Créditos de desarrollo</h3>
            <p className="footer__credits">
              Proyecto de desarrollo 3D para Programación Gráfica II. Modelado en Blender, motor Unity 6 URP, multijugador local en pantalla dividida e identidad cultural de Pucarani.
            </p>
          </div>
        </div>

        <div className="footer__bottom">
          <span>La Bicicleta de los Huancas: La Gran Carrera · 2026</span>
          <span>Tráiler, capturas y audio pertenecientes al proyecto oficial en Unity 6</span>
        </div>
      </div>
    </footer>
  )
}
