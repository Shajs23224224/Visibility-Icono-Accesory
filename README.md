# AccessoryVisibilityFix 1.0.0

Plugin para TShock 6.2.1 / Terraria 1.4.5.8 (SSC) que persiste en SQLite la visibilidad de accesorios de los tres loadouts.

## Archivos y compilación

El proyecto completo (código fuente, pruebas, simulación, configuración y esquema SQLite) está en [AccessoryVisibilityFix-source.zip](./AccessoryVisibilityFix-source.zip). Se conserva la estructura original del paquete.

El workflow de GitHub Actions compila con **.NET SDK 9**, ejecuta las pruebas unitarias y publica el DLL como artefacto cuando termina correctamente. También se añadirá el binario a `dist/` tras confirmar la compilación.

```bash
unzip AccessoryVisibilityFix-source.zip -d source
dotnet test source/tests/AccessoryVisibilityFix.Tests/AccessoryVisibilityFix.Tests.csproj -c Release
dotnet build source/src/AccessoryVisibilityFix/AccessoryVisibilityFix.csproj -c Release
```

## Instalación

1. Haz una copia de seguridad de la carpeta `tshock/`.
2. Copia `AccessoryVisibilityFix.dll` a `ServerPlugins/`.
3. Copia `tshock/AccessoryVisibilityFix.json` a la carpeta `tshock/` si quieres personalizar los valores. La base SQLite se crea automáticamente en ejecución.
4. Reinicia el servidor y comprueba que aparece `[AVF] Cargado.`.

## Configuración

| Clave | Uso |
|---|---|
| `Enabled` | Activa el plugin |
| `DatabaseFile` | Nombre de la base SQLite dentro de `tshock/` |
| `KeyByAccount` | `false`: UUID. `true`: UUID + cuenta TShock |
| `DebugLog` | Registro detallado |

Los cambios de configuración requieren reiniciar. El comando `/avf` muestra la visibilidad persistida.

## Validación en servidor real pendiente

- [ ] Configurar combinaciones distintas en loadouts 1, 2 y 3.
- [ ] Alternar 1 → 2 → 3 → 1 varias veces, también rápidamente.
- [ ] Desconectar/reconectar y reiniciar el servidor.
- [ ] Probar con /login y con UUID.
- [ ] Comprobar dos jugadores simultáneos y la visibilidad vista por otros.
- [ ] Confirmar que objetos, estadísticas, vanity y tintes no cambian.

La validación automatizada no sustituye la prueba final en un servidor TShock real.