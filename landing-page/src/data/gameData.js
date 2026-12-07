export const SLIDES = [
  { id: 'inicio', shortLabel: 'Inicio', navLabel: 'Inicio' },
  { id: 'sobre-el-juego', shortLabel: 'Historia', navLabel: 'Sobre el juego' },
  { id: 'personajes', shortLabel: 'Personajes', navLabel: 'Personajes' },
  { id: 'niveles', shortLabel: 'Niveles', navLabel: 'Niveles' },
  { id: 'bicicletas', shortLabel: 'Bicicletas', navLabel: 'Bicicletas' },
  { id: 'multijugador', shortLabel: 'Multijugador', navLabel: 'Multijugador' },
  { id: 'galeria', shortLabel: 'Galería', navLabel: 'Galería' },
  { id: 'trailer', shortLabel: 'Tráiler', navLabel: 'Tráiler' },
  { id: 'cta', shortLabel: 'Aventura', navLabel: 'Aventura' },
]

export const HERO_DATA = {
  badge: 'Pucarani, Altiplano de Bolivia · Unity 6 URP',
  title: 'LA BICICLETA DE LOS HUANCAS',
  subtitle: 'LA GRAN CARRERA',
  tagline: '“Una aventura andina sobre dos ruedas”',
  heroImage: '/images/hero-duelo-andino.webp',
  heroImageAlt:
    'Arte principal de La Bicicleta de los Huancas: Heleuterio y Silverio en duelo ciclista al atardecer andino',
  previewImage: '/images/nivel1-fiesta.webp',
  previewAlt: 'Escenario 3D de la plaza festiva de Pucarani renderizado en Unity 6 URP',
  chips: [
    { label: 'Motor', value: 'Unity 6 URP' },
    { label: 'Niveles', value: '3 Escenarios Conectados' },
    { label: 'Modo Local', value: 'Pantalla Dividida 2P' },
  ],
}

export const ABOUT_DATA = {
  description:
    'Embárcate en una aventura por Pucarani, donde la cultura, la tradición y la velocidad se unen en una experiencia llena de desafíos. Explora el pueblo, participa en sus festividades, mejora tu bicicleta y prepárate para la gran carrera hacia el Calvario.',
  pillars: [
    {
      title: 'Cultura de Pucarani',
      desc: 'Plaza festiva con carpas de aguayo, música de caporales, feria comercial, apachetas sagradas y ofrendas a la Pachamama.',
    },
    {
      title: 'Progresión Real',
      desc: 'Tus puntos, medallas, coleccionables y mejoras mecánicas acumuladas acompañan tu desempeño hasta la cumbre.',
    },
    {
      title: 'Competencia Directa',
      desc: 'Heleuterio (J1) y Silverio (J2) se miden en tiempo real sobre una misma pantalla dividida sin perder fluidez.',
    },
  ],
  showcases: [
    {
      id: 'fiesta',
      title: 'Plaza y Tradición Viva',
      caption: 'Arcos ceremoniales, bandera nacional, puestos feriales, noria y carrusel.',
      image: '/images/nivel1-fiesta.webp',
    },
    {
      id: 'pueblo',
      title: 'Pueblo Ampliado y Gran Feria',
      caption: 'Recorrido comercial y rural en el Nivel 2 hacia el taller de Don Braulio.',
      image: '/images/nivel2-pueblo.webp',
    },
    {
      id: 'cumbre',
      title: 'Horizonte del Cerro El Calvario',
      caption: 'Meta del torneo en el Santuario de la Cumbre tras 35 metros de desnivel.',
      image: '/images/nivel3-calvario-cumbre.webp',
    },
  ],
}

export const CHARACTERS_DATA = [
  {
    id: 'heleuterio',
    name: 'Heleuterio Huanca',
    role: 'Jugador 1 · Protagonista',
    badge: 'MTB Chachapuma Andina',
    accent: 'Azul y Dorado',
    summary:
      'Ciclista intrépido de Pucarani equipado con su chullo tricolor y jersey azul con franja dorada. Representa el espíritu competitivo del pueblo en cada desafío y lidera la ruta izquierda en pantalla dividida.',
    details: [
      'Controles dedicados: W A S D + E + Espacio + Shift Izq.',
      'Bicicleta oficial: Chachapuma Andina con cuadro reforzado.',
      'Participa en minijuegos de la fiesta, encargos y ascenso al Calvario.',
    ],
    image: '/images/personaje-heleuterio.webp',
  },
  {
    id: 'silverio',
    name: 'Silverio Huanca',
    role: 'Jugador 2 · Rival y Compañero',
    badge: 'MTB Cóndor del Altiplano',
    accent: 'Carmesí y Turquesa',
    summary:
      'Veloz competidor vestido con chaqueta carmesí, cuello turquesa y chullo andino. Se enfrenta cara a cara con Heleuterio por las medallas del torneo o coopera hombro a hombro en la Ofrenda a la Pachamama.',
    details: [
      'Controles dedicados: Flechas + Enter + Ctrl Der. + Shift Der.',
      'Bicicleta oficial: Cóndor del Altiplano.',
      'Duelo directo en tiempo real por el mejor puntaje hacia la cima.',
    ],
    image: '/images/personaje-silverio.webp',
  },
  {
    id: 'don-braulio',
    name: 'Don Braulio',
    role: 'Maestro Mecánico del Taller',
    badge: 'Nivel 2 · Taller de Pucarani',
    accent: 'Chaqueta Dorada y Sombrero Andino',
    summary:
      'El mecánico más respetado de Pucarani. Desde su taller revisa el estado de las bicicletas y dirige la calibración de cuadro, piñón, cadena y neumáticos antes de la gran subida.',
    details: [
      'Supervisa la reparación técnica de 5 etapas en el Nivel 2.',
      'Habilita las mejoras físicas de velocidad, tracción y viento.',
      'Prepara ambas bicicletas para soportar las ráfagas del Calvario.',
    ],
    image: '/images/personaje-don-braulio.webp',
  },
  {
    id: 'dona-tomasa',
    name: 'Doña Tomasa',
    role: 'Artesana y Comerciante',
    badge: 'Feria Tradicional de Pucarani',
    accent: 'Pollera Terracota y Bombín Paceño',
    summary:
      'Figura esencial de la feria local. Coordina los puestos culturales de la festividad, custodia tradiciones andinas y encomienda entregas clave a los ciclistas por el pueblo.',
    details: [
      'Presente en los puestos tradicionales y la Gran Feria Comercial.',
      'Conecta las actividades festivas con los encargos del pueblo.',
      'Atuendo típico altiplánico con detalles bordados en dorado.',
    ],
    image: '/images/personaje-dona-tomasa.webp',
  },
  {
    id: 'tato-huanca',
    name: 'Tato Huanca',
    role: 'Aprendiz y Juez de Largada',
    badge: 'Asistencia Mecánica y Ruta',
    accent: 'Jersey Verde con Banda Dorada',
    summary:
      'Joven aprendiz del taller y cronometrista oficial de la comunidad. Asiste a Don Braulio durante las pruebas técnicas y verifica que cada participante respete los hitos del circuito.',
    details: [
      'Apoya las tareas técnicas dentro del Taller de Pucarani.',
      'Supervisa la salida hacia el trazado del Cerro El Calvario.',
      'Guía la progresión entre pruebas del pueblo y montaña.',
    ],
    image: '/images/personaje-tato-huanca.webp',
  },
  {
    id: 'padre-justino',
    name: 'Padre Justino',
    role: 'Anfitrión de la Fiesta y Ceremonia',
    badge: 'Escenario Principal y Cumbre',
    accent: 'Sotana Oscura y Estola Morada',
    summary:
      'Autoridad espiritual y maestro de ceremonias de Pucarani. Da la bienvenida en el tablado central de la Gran Fiesta y aguarda en el Santuario de la Cumbre para bendecir a los vencedores.',
    details: [
      'Recibe a los jugadores en el escenario principal del Nivel 1.',
      'Encabeza la ceremonia final en el Santuario del Calvario.',
      'Símbolo de unión comunitaria entre la fiesta y la carrera.',
    ],
    image: '/images/personaje-padre-justino.webp',
  },
  {
    id: 'cholita-comparsa',
    name: 'Bailarina de Comparsa',
    role: 'Folclore y Alegría de la Plaza',
    badge: 'Festividad del Altiplano',
    accent: 'Pollera Magenta y Dorado',
    summary:
      'Parte vibrante de las comparsas y celebraciones en la plaza principal. Acompaña con colorido el ambiente festivo alrededor del tablado, el carrusel y los puestos de desafío.',
    details: [
      'Aporta identidad cultural boliviana a las celebraciones.',
      'Presente en la plaza central durante los festejos de Pucarani.',
      'Vestimenta tradicional estilizada en alta definición.',
    ],
    image: '/images/personaje-cholita-comparsa.webp',
  },
  {
    id: 'musico-sikuri',
    name: 'Músico Sikuri',
    role: 'Intérprete de Zampoña Andina',
    badge: 'Ritmo de los Andes',
    accent: 'Rojo Festivo y Zampoña',
    summary:
      'Integrante de la banda tradicional que anima la fiesta con melodías altiplánicas. Su interpretación acompaña el espíritu del minijuego musical Ritmo de los Andes.',
    details: [
      'Representa la música autóctona y el pulso festivo del pueblo.',
      'Porta zampoña tradicional y sombrero regional.',
      'Ambienta las celebraciones junto al escenario principal.',
    ],
    image: '/images/personaje-musico-sikuri.webp',
  },
]

export const LEVELS_DATA = [
  {
    id: 'nivel-1',
    number: 'Nivel 01',
    tag: 'Festividad y Minijuegos',
    title: 'La Gran Fiesta de Pucarani',
    summary:
      'Explora la plaza en plena celebración bajo la guía del Padre Justino, recorre los puestos tradicionales y suma preparación antes de salir a ruta.',
    image: '/images/nivel1-fiesta.webp',
    secondaryImage: '/images/nivel1-puestos.webp',
    secondaryLabel: 'Puestos tradicionales de minijuegos',
    metric: '6 puestos + 12 coleccionables',
    features: [
      '6 minijuegos: La Puntería del Ciclista, Ritmo de los Andes, El Desafío de los Aros, Memoria de los Huancas, Preparación del Campeón y Ofrenda a la Pachamama.',
      'Escenario principal con Padre Justino, feria gastronómica, noria y carrusel activos.',
      'Recolección de 12 objetos conmemorativos y recorrido libre en bicicleta opcional.',
    ],
  },
  {
    id: 'nivel-2',
    number: 'Nivel 02',
    tag: 'Pueblo y Mecánica',
    title: 'El Desafío de los Huancas',
    summary:
      'Recorre el pueblo ampliado, colabora con la Gran Feria Comercial, cumple encargos por la zona rural y pon a punto tu bicicleta en el taller.',
    image: '/images/nivel2-pueblo.webp',
    secondaryImage: '/images/nivel2-taller.webp',
    secondaryLabel: 'Taller mecánico de Don Braulio',
    metric: '5 etapas de taller + 18 objetivos',
    features: [
      'Zonas diferenciadas: Pueblo Ampliado, Gran Feria Comercial, Zona Rural y Silos.',
      'Taller de Don Braulio y Tato Huanca con reparación técnica guiada en 5 etapas.',
      '6 encargos de habitantes, 6 tesoros ocultos y 6 cargas urgentes cooperativas.',
    ],
  },
  {
    id: 'nivel-3',
    number: 'Nivel 03',
    tag: 'Ascenso Final',
    title: 'La Gran Carrera de los Huancas',
    summary:
      'Enfrenta el circuito urbano completo de Pucarani y asciende por el zig-zag del Cerro El Calvario superando ráfagas de viento hasta la cima.',
    image: '/images/nivel3-calvario-salida.webp',
    secondaryImage: '/images/nivel3-calvario-cumbre.webp',
    secondaryLabel: 'Llegada al Santuario de la Cumbre',
    metric: '8 hitos · 35 m de desnivel',
    features: [
      'Trazado urbano Mapa_Pucarani completo conectado al ascenso en zig-zag hacia el Santuario.',
      '6 estaciones de montaña, 4 Apachetas andinas y 98 coleccionables en ruta.',
      'Obstáculos dinámicos: peñascos, terreno inclinado y 3 zonas de ráfagas de viento.',
    ],
  },
]

export const BIKE_UPGRADES = [
  {
    id: 'cuadro',
    name: 'Cuadro reforzado',
    bonus: '+25 % estabilidad al viento',
    summary:
      'Estructura tubular de aleación andina diseñada para absorber vibraciones del empedrado y resistir las 3 zonas de ráfagas laterales en el Cerro El Calvario.',
    statsDelta: { speed: 4, accel: 4, handling: 8, wind: 25 },
  },
  {
    id: 'pinon',
    name: 'Piñón de montaña',
    bonus: '+25 % aceleración · -20 % freno en subida',
    summary:
      'Relación de marchas optimizada para pendientes exigentes, ideal para recuperar cadencia al salir de curvas cerradas en el zig-zag hacia el santuario.',
    statsDelta: { speed: 6, accel: 25, handling: 6, wind: 4 },
  },
  {
    id: 'cadena',
    name: 'Cadena reforzada',
    bonus: '+20 % velocidad máxima (67.2 km/h)',
    summary:
      'Transmisión “Cadena Andina” de alta tensión que eleva el tope de velocidad base de 56 km/h hasta 67.2 km/h en las rectas del pueblo y tramos abiertos.',
    statsDelta: { speed: 20, accel: 8, handling: 4, wind: 2 },
  },
  {
    id: 'neumaticos',
    name: 'Neumáticos de tracción',
    bonus: '+30 % giro y frenado',
    summary:
      'Labrado profundo para tierra compacta, piedra y adoquín altiplánico, entregando precisión al esquivar peñascos y trazar horquillas a gran velocidad.',
    statsDelta: { speed: 4, accel: 10, handling: 30, wind: 8 },
  },
]

export const MULTIPLAYER_DATA = {
  highlights: [
    {
      title: 'Pantalla dividida',
      desc: 'Vista vertical simultánea en tiempo real para que ambos corredores vean todo el trazado.',
    },
    {
      title: 'Dos jugadores',
      desc: 'Control independiente en un mismo teclado: Heleuterio (J1) frente a Silverio (J2).',
    },
    {
      title: 'Competencia y diversión',
      desc: 'Duelo directo por puntajes, medallas, minijuegos y llegada al Santuario de la Cumbre.',
    },
    {
      title: 'Experiencia compartida',
      desc: 'Cooperación en la Ofrenda a la Pachamama, entregas de pueblo y carrera final.',
    },
  ],
  views: [
    {
      id: 'split-nivel-2',
      label: 'Nivel 2 · Pueblo y Encargos',
      image: '/images/nivel2-splitscreen.webp',
      leftCaption: 'J1 (Heleuterio) recorre la zona comercial',
      rightCaption: 'J2 (Silverio) coordina rutas rurales',
    },
    {
      id: 'split-nivel-3',
      label: 'Nivel 3 · Duelo en el Calvario',
      image: '/images/nivel3-splitscreen.webp',
      leftCaption: 'J1 asciende por el zig-zag inicial',
      rightCaption: 'J2 acelera con impulso rumbo a la meta',
    },
  ],
  controls: {
    j1: {
      name: 'Jugador 1 · Heleuterio',
      bindings: [
        { keys: 'W A S D', action: 'Pedalear y girar' },
        { keys: 'E', action: 'Interactuar / Puestos / Taller' },
        { keys: 'Espacio', action: 'Saltar / Freno / Truco' },
        { keys: 'Shift Izq.', action: 'Impulso de velocidad' },
      ],
    },
    j2: {
      name: 'Jugador 2 · Silverio',
      bindings: [
        { keys: 'Flechas', action: 'Pedalear y girar' },
        { keys: 'Enter', action: 'Interactuar / Puestos / Taller' },
        { keys: 'Ctrl Der.', action: 'Saltar / Freno / Truco' },
        { keys: 'Shift Der.', action: 'Impulso de velocidad' },
      ],
    },
  },
}

export const GALLERY_CATEGORIES = [
  'Todas',
  'Fiesta de Pucarani',
  'Pueblo y taller',
  'Personajes',
  'Bicicletas',
  'Circuito de montaña',
  'Momentos de carrera',
]

export const GALLERY_ITEMS = [
  {
    id: 'gal-fiesta-plaza',
    category: 'Fiesta de Pucarani',
    title: 'Plaza festiva de Pucarani',
    caption:
      'Vista panorámica del Nivel 1 con arcos ceremoniales, banderas y el público reunido.',
    image: '/images/nivel1-fiesta.webp',
  },
  {
    id: 'gal-fiesta-puestos',
    category: 'Fiesta de Pucarani',
    title: 'Puestos tradicionales de minijuegos',
    caption:
      'Zona de desafíos: puntería, ritmo andino, aros, memoria y ofrenda cooperativa.',
    image: '/images/nivel1-puestos.webp',
  },
  {
    id: 'gal-pueblo-ciclistas',
    category: 'Pueblo y taller',
    title: 'Calles de Pucarani y Gran Feria',
    caption:
      'Nivel 2 con circulación urbana, puestos comerciales y rutas de encargos.',
    image: '/images/nivel2-pueblo.webp',
  },
  {
    id: 'gal-taller-braulio',
    category: 'Pueblo y taller',
    title: 'Taller mecánico de Don Braulio',
    caption:
      'Estación técnica de 5 etapas junto a Tato Huanca para calibrar la bicicleta.',
    image: '/images/nivel2-taller.webp',
  },
  {
    id: 'gal-opciones',
    category: 'Pueblo y taller',
    title: 'Centro de configuración y audio',
    caption: 'Interfaz de opciones del juego con identidad gráfica de la región.',
    image: '/images/pantalla-opciones.webp',
  },
  {
    id: 'gal-pj-heleuterio',
    category: 'Personajes',
    title: 'Heleuterio Huanca (Jugador 1)',
    caption: 'Protagonista con chullo andino, jersey azul y dorado.',
    image: '/images/personaje-heleuterio.webp',
    portrait: true,
  },
  {
    id: 'gal-pj-silverio',
    category: 'Personajes',
    title: 'Silverio Huanca (Jugador 2)',
    caption: 'Competidor con chaqueta carmesí, cuello turquesa y chullo festivo.',
    image: '/images/personaje-silverio.webp',
    portrait: true,
  },
  {
    id: 'gal-pj-don-braulio',
    category: 'Personajes',
    title: 'Don Braulio · Maestro Mecánico',
    caption: 'Encargado de las cinco etapas de calibración en el taller del pueblo.',
    image: '/images/personaje-don-braulio.webp',
    portrait: true,
  },
  {
    id: 'gal-pj-dona-tomasa',
    category: 'Personajes',
    title: 'Doña Tomasa · Artesana Local',
    caption: 'Representante de la feria comercial y las tradiciones de Pucarani.',
    image: '/images/personaje-dona-tomasa.webp',
    portrait: true,
  },
  {
    id: 'gal-pj-padre-justino',
    category: 'Personajes',
    title: 'Padre Justino · Anfitrión',
    caption: 'Guía de la festividad en la plaza y ceremonia en el santuario.',
    image: '/images/personaje-padre-justino.webp',
    portrait: true,
  },
  {
    id: 'gal-bicicletas-mtb',
    category: 'Bicicletas',
    title: 'MTB Chachapuma Andina y Cóndor del Altiplano',
    caption:
      'Detalle de cuadros reforzados, piñones de montaña, cadenas y neumáticos de tracción.',
    image: '/images/bicicletas-mtb.webp',
  },
  {
    id: 'gal-calvario-salida',
    category: 'Circuito de montaña',
    title: 'Largada hacia el Cerro El Calvario',
    caption:
      'Inicio del Nivel 3 conectando el circuito urbano con la ruta ascendente.',
    image: '/images/nivel3-calvario-salida.webp',
  },
  {
    id: 'gal-calvario-cumbre',
    category: 'Circuito de montaña',
    title: 'Santuario de la Cumbre y ceremonia',
    caption:
      'Meta tras 8 hitos de montaña, 4 apachetas y 35 metros de desnivel.',
    image: '/images/nivel3-calvario-cumbre.webp',
  },
  {
    id: 'gal-carrera-n2',
    category: 'Momentos de carrera',
    title: 'Pantalla dividida en El Desafío de los Huancas',
    caption: 'Acción simultánea para dos jugadores recorriendo el pueblo ampliado.',
    image: '/images/nivel2-splitscreen.webp',
  },
  {
    id: 'gal-carrera-n3',
    category: 'Momentos de carrera',
    title: 'Duelo final en pantalla dividida',
    caption: 'Ascenso paralelo hacia la meta del Cerro El Calvario.',
    image: '/images/nivel3-splitscreen.webp',
  },
]

export const TRAILER_DATA = {
  videoSrc: '/video/Teaser_Huancas_60s_Gameplay_Real%20(1).mp4',
  posterSrc: '/images/hero-duelo-andino.webp',
  title: 'Tráiler Oficial · Gameplay Real en Pucarani (60 s)',
  subtitle:
    'Secuencia grabada directamente en Unity 6 URP mostrando la fiesta, el taller mecánico, la pantalla dividida y el ascenso al Cerro El Calvario.',
}
