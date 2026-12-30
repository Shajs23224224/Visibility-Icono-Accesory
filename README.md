# AccessoryVisibilityFix

Plugin para **TShock 6.2.1 / Terraria 1.4.5.8 (SSC)** que persiste en SQLite la visibilidad de accesorios de los tres loadouts.

## Compilar

El proyecto usa **.NET 9**. El workflow de GitHub Actions restaura dependencias, ejecuta pruebas unitarias, compila el plugin y publica el DLL.

```bash
dotnet restore src/AccessoryVisibilityFix/AccessoryVisibilityFix.csproj
dotnet test tests/AccessoryVisibilityFix.Tests/AccessoryVisibilityFix.Tests.csproj -c Release
dotnet build src/AccessoryVisibilityFix/AccessoryVisibilityFix.csproj -c Release
```

El binario compilado se guarda en `dist/AccessoryVisibilityFix.dll` y también como artefacto de Actions.

## Instalación

1. Haz una copia de seguridad de la carpeta `tshock/`.
2. Copia `dist/AccessoryVisibilityFix.dll` a `ServerPlugins/`.
3. La configuración opcional está en `tshock/AccessoryVisibilityFix.json`. La base SQLite se crea/gestiona en tiempo de ejecución.
4. Reinicia el servidor y confirma el mensaje `[AVF] Cargado.`.

## Configuración

| Clave | Uso |
|---|---|
| `Enabled` | Activa el plugin |
| `DatabaseFile` | Nombre de la base SQLite dentro de `tshock/` |
| `KeyByAccount` | `false`: UUID. `true`: UUID + cuenta TShock |
| `DebugLog` | Registro detallado |

Los cambios de configuración requieren reiniciar. El comando `/avf` muestra la visibilidad persistida.

## Comprobaciones en servidor real pendientes

- [ ] Configurar combinaciones distintas en loadouts 1, 2 y 3.
- [ ] Alternar 1 → 2 → 3 → 1 repetidamente, también rápido.
- [ ] Desconectar/reconectar y reiniciar el servidor.
- [ ] Probar con /login y con UUID.
- [ ] Comprobar jugadores simultáneos y lo que ven los demás.
- [ ] Confirmar que objetos, estadísticas, vanity y tintes permanecen intactos.

La compilación y las pruebas automatizadas no sustituyen las pruebas finales en un servidor TShock real.
