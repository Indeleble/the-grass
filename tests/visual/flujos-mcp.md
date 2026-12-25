# Flujos a comprobar en el juego con el MCP de Godot

Comprobaciones de extremo a extremo que los tests no cubren. Se pasan antes de dar por buena una historia visible de las herramientas.

## Arranque
1. Compilar: `dotnet build TheGrass.sln`.
2. En la misma tanda: `tools/juego-mcp.ps1` en segundo plano y `run_project` con `attach: true`.
3. Esperar unos 20 s (`simulate_input`, `wait`) hasta que salgan los botones Caminos y Terreno.
4. Ventana de 1600x900: las coordenadas de abajo son de la vista inicial, con la semilla por defecto.

El juego arranca **en pausa**: lo confirmado queda «En cola» hasta que el reloj corre (tecla Espacio).

## Flujos
| Id | Pasos | Debe verse | Resultado 2026-12-25 |
|---|---|---|---|
| F1 camino construido | Caminos; clic (1000,500) y (1180,520); Intro; Espacio; esperar 8 s | El camino entero sobre el terreno | FALLA: tres manchas sueltas (la 023c no esta hecha) |
| F2 segundo tramo | Tras F1: clic (1090,400) y (1090,512); Intro; esperar 5 s | Los dos caminos construidos | FALLA: misma causa; lo construido solo se ve como rayas al dibujar |
| F3 dos planos en cola | Espacio (pausa); plano (1000,650)-(1200,660), Intro; plano (1090,580)-(1090,730), Intro; Espacio | Los dos se construyen | FALLA: el segundo da «Rechazado: el terreno cambio desde que confirmaste» |
| F4 zanja aislada | Terreno, Excavar; (960,280)-(1080,280); Intro; esperar 25 s | Zanja seca | OK |
| F5 zanja cerca del rio sin tocarlo | (1030,610)-(1330,610) | Zanja seca | OK |
| F6 zanja que toca la charca | (1010,760)-(1300,760) | Entra agua (la charca esta unida al rio) | OK |

Para repulsar: Descartar abre un dialogo; hay que pulsar su boton antes de cambiar de herramienta.
