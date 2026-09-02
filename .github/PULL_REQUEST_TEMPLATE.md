<!--
Convención de branch (GitFlow): feature/<id-issue>-<slug-corto>
Ejemplos: feature/1.3-registro-usuario · feature/3.2-resolucion-reservas
La branch sale de `develop` y la PR mergea contra `develop` (nunca directo a `main`).
-->

## Issue vinculada

Closes #<número de issue en GitHub>
<!-- ID interno del plan de fases (ej. 1.3), para cruzar con el documento de referencia: -->

## Resumen de cambios

<!-- Qué se hizo y por qué, en 2-3 líneas. No hace falta repetir el detalle que ya está en la issue. -->

## Autor(es)

<!-- @usuario1 (@usuario2 si fue pair programming — indicar quién hizo qué) -->

## Checklist

- [ ] Probé el "Escenario esperado" de la issue vinculada y da el resultado que describe.
- [ ] Compila y corre localmente sin errores (`dotnet build` de la solución completa, no solo mi proyecto).
- [ ] No dejé código comentado, `TODO`s sin explicar, ni prints/logs de debug.
- [ ] Si toqué una clase compartida con otra feature (`VehiculoRepository`, `HistorialService`, etc.), avisé en la issue o en el equipo.
