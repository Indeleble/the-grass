# Revisión previa: `sesion/r1089-pasarela-trazar` (herramientas 111)

**Revisión de la principal** (interfaz: `src/Presentation`, controles de presentación y tests; `sesiones.md`, regla 7), 2026-12-28. Leído el diff; no ejecutado.

Veredicto: APROBADA
Hallazgos abiertos: 0
Deuda solucionable pendiente: 0

## Comprobado
- Dos clics cierran el trazo de pasarela; no hay curvas, ni se reabre, ni se continúa un camino con ella.
- La clase del trazo sigue fijada en su primer punto: cambiar de subherramienta a mitad no convierte un camino en pasarela.
- La pasarela deja de estar apagada en el selector y usa el contexto de teclas de dibujo.

## Comportamiento a confirmar por el usuario (no es defecto)
- Tras el segundo clic, el clic derecho y Esc no quitan ese extremo (regla 2b): para rehacerla se descarta el plano.
- Sobre el extremo de un trazo del plano el imán anuncia «prolongar», aunque con Pasarela empiece otro trazo unido.

## Pendiente del usuario
- Captura y las seis cosas que lista la ficha.
