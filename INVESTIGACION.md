# Investigación y supuestos

Fecha: 2026-12-29. Fuente de TShock consultada: rama `general-devel` (no el tag `v6.2.1`).

## Comprobado en fuentes
- **Causa raíz**: `PlayerData` (SSC) tiene un solo `hideVisuals` y un `currentLoadoutIndex`; solo se guarda la
  visibilidad del loadout activo.
  https://github.com/Pryaxis/TShock/blob/general-devel/TShockAPI/PlayerData.cs
- `RestoreCharacter` asigna `TPlayer.hideVisibleAccessory = hideVisuals` (por referencia) y envía `SyncLoadout`.
- TShock registra `HandleSyncLoadout` para `PacketTypes.SyncLoadout`.
  https://github.com/Pryaxis/TShock/blob/general-devel/TShockAPI/GetDataHandlers.cs
- Paquete 147: `u8 jugador, u8 loadout, u16 visibilidad` (un colaborador de TShock, 2025, era 1.4.4).
  https://github.com/Pryaxis/TShock/discussions/3143
- Nombres de argumentos de los hooks TSAPI (fork antiguo de TSAPI).
  https://github.com/NyxStudios/ModBox/blob/master/Server/TerrariaApi.Server/HookManager.cs
- El paquete NuGet `TShock 6.2.1` (.NET 9) existe. https://www.nuget.org/packages/TShock/
- TShock 6.2.1 = Terraria 1.4.5.8, OTAPI 3.3.14. https://github.com/Pryaxis/TShock/releases/tag/v6.2.1

No se pudo leer: el cuerpo de `HandleSyncLoadout` y `HandlePlayerInfo` (página truncada), el código de
Terraria 1.4.5.8 ni los binarios de OTAPI/TSAPI. No había SDK de .NET ni red para descargarlo.

## Supuestos (de conocimiento de 1.4.4 / TSAPI, sin verificar en 1.4.5.8)
| # | Supuesto | Si falla | Cómo verlo |
|---|----------|----------|------------|
| 1 | El clic en el ojo envía `PlayerInfo` y el servidor actualiza `TPlayer` | No se guardan los clics | Log `guardado=` no cambia |
| 2 | Con SSC el cliente aplica un `PlayerInfo` propio a su loadout activo | No se restaura en pantalla | `/avf` correcto, iconos mal |
| 3 | El layout del 147 no cambió en 1.4.5 | No restaura al cambiar | Log `cliente=` incoherente |
| 4 | TShock no marca `Handled` un 147 válido | No restaura al cambiar | Log `rechazado` |
| 5 | Existe `NetGreetPlayer` y `PlayerPostLogin` ocurre tras restaurar SSC | Falla al reconectar | Falta log `restaurado` |
| 6 | Mayor prioridad TSAPI se ejecuta primero | Mínimo: el 147 se procesa antes que TShock | Solo afecta a jugadores bloqueados |
| 7 | `ApiVersion(2, 1)` sigue vigente | El plugin no carga | Consola |
| 8 | `TrySwitchingLoadout` es público (figura en la documentación de tModLoader) | No compila | `dotnet build` |

## Diseño
- Carga desde SQLite al primer uso; el loadout activo se aplica en el greet (o tras `/login`).
- Los otros dos se aplican cuando el jugador los selecciona: el protocolo solo permite fijar la visibilidad
  del loadout activo, y forzar cambios de loadout tocaría equipamiento.
- La corrección se envía como `PlayerInfo`, no como 147: un 147 atrasado hace que el cliente vuelva a cambiar
  de loadout (en el modelo de `tests/simulacion` eso deja estados divergentes).
- Clic hecho con la corrección en vuelo: se fusiona (un clic = un bit). En un caso límite el icono puede no
  quedar como se pulsó, pero cliente, servidor y base coinciden; basta pulsar otra vez.
