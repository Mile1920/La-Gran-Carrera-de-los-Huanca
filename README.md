# La Bicicleta de los Huancas: La Gran Carrera

Repositorio oficial del proyecto **La Bicicleta de los Huancas: La Gran Carrera**, ambientado en Pucarani (Altiplano de Bolivia). Incluye tanto el videojuego 3D desarrollado en **Unity 6 (URP)** como la **landing page promocional** en **React + Vite**.

## Estructura del repositorio

- **`/` (Raíz)** — Proyecto principal del videojuego en **Unity 6 URP**:
  - `Assets/` — Escenas jugables (`Menu_Principal`, `Opciones`, `Mapa_Jugable`, `Nivel2_Recoleccion`, `CalvarioRace`), personajes 3D, bicicletas MTB, terreno PBR, scripts C# y audio (`Caporales Alegre.mp3`).
  - `Packages/` y `ProjectSettings/` — Configuración y paquetes del proyecto Unity.
  - `Manual_Usuario_La_Bicicleta_de_los_Huancas.docx` — Manual completo de usuario con controles J1/J2, niveles, minijuegos y sistema de mejoras.
- **`/landing-page/`** — Sitio web oficial tipo carrusel desarrollado con **React 19 + Vite 8**:
  - Presentación de los 3 niveles, laboratorio de personalización de bicicletas, modo pantalla dividida, galería filtrable con retratos individuales de cada personaje y reproductor del tráiler oficial (`public/video/`).

## Cómo ejecutar la landing page

```bash
cd landing-page
npm install
npm run dev
```

## Cómo abrir el videojuego

1. Abre **Unity Hub** y selecciona **Add → Add project from disk** apuntando a la raíz de este repositorio.
2. Ejecuta desde `Assets/Scenes/Menu_Principal.unity`.
