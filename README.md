# AccessoryVisibilityFix 1.0.0

Plugin TShock 6.2.1 / Terraria 1.4.5.8 (SSC) que guarda en SQLite la visibilidad de accesorios de los tres loadouts.

> **Estado: pendiente de validación en un servidor real.** La lógica dispone de pruebas unitarias y una simulación del protocolo; la carga y el comportamiento final deben verificarse en producción.

## Compilar (.NET 9 SDK)

```bash
dotnet test tests/AccessoryVisibilityFix.Tests
dotnet build src/AccessoryVisibilityFix -c Release
```

El repositorio incluye GitHub Actions para ejecutar las pruebas y generar el DLL como artefacto descargable.

## Instalar

1. Haz una copia de seguridad de la carpeta `tshock/`.
2. Copia `AccessoryVisibilityFix.dll` a `ServerPlugins/`.
3. Copia `tshock/AccessoryVisibilityFix.json` a tu carpeta `tshock/` si quieres ajustar la configuración. La base se crea automáticamente; no sobrescribas una base que ya esté en uso.
4. Reinicia el servidor. Debe aparecer `[AVF] Cargado.`

## Configuración

| Clave | Uso |
|---|---|
| `Enabled` | Activa el plugin |
| `DatabaseFile` | Nombre del SQLite dentro de `tshock/` |
| `KeyByAccount` | `false`: por UUID. `true`: UUID + cuenta (varias cuentas en un mismo dispositivo) |
| `DebugLog` | Registro detallado |

Los cambios requieren reiniciar. El comando `/avf` muestra lo guardado.

## Validación en producción

- [ ] En el loadout 1 oculta algunos accesorios; configura otra combinación en el 2 y en el 3; `/avf` debe coincidir.
- [ ] Alterna 1 → 2 → 3 → 1 varias veces, también rápidamente.
- [ ] Desconecta y reconecta; revisa los tres loadouts.
- [ ] Reinicia el servidor; revisa los tres loadouts.
- [ ] Repite entrando con `/login` en lugar de UUID.
- [ ] Dos jugadores en dispositivos distintos a la vez.
- [ ] Otro jugador ve correctamente tus accesorios ocultos.
- [ ] Objetos, estadísticas, vanity y tintes permanecen intactos.

## Notas

- La primera vez, cada loadout toma la visibilidad que tenga el cliente cuando se selecciona por primera vez.
- Con `KeyByAccount=false`, clientes con el mismo UUID comparten configuración.
- Para desinstalar, borra el DLL; no modifica `tshock.sqlite`.
