# mcp-tributario-co

[![Calidad](https://github.com/LaskerOne/mcp-tributario-co/actions/workflows/calidad.yml/badge.svg)](https://github.com/LaskerOne/mcp-tributario-co/actions/workflows/calidad.yml)

Servidor [MCP](https://modelcontextprotocol.io) en .NET 10 que les da a Claude y a
otros agentes de IA cálculos tributarios de Colombia **exactos y con fuente**: dígito
de verificación del NIT, festivos y días hábiles, UVT y TRM.

Un modelo de lenguaje se equivoca justo en esto: suma mal un módulo 11, olvida que
un festivo se trasladó al lunes o usa una UVT de otro año. Con este servidor el
modelo no calcula: pregunta, y cada respuesta cita de dónde sale la cifra.

## Herramientas

| Herramienta | Qué hace |
|---|---|
| `digito_verificacion_nit` | DV de un NIT con el algoritmo de la DIAN. Acepta `800.197.268`. |
| `validar_nit` | Dice si `800197268-4` es válido. |
| `festivos_colombia` | Festivos de un año según la Ley 51 de 1983. |
| `es_dia_habil` | Si una fecha es hábil y, si no, qué festivo es. |
| `sumar_dias_habiles` | Cuenta N días hábiles como se cuentan los términos legales. |
| `uvt_a_pesos` / `pesos_a_uvt` | Conversión con la UVT oficial del año y su resolución. |
| `consultar_trm` | TRM vigente en una fecha, desde datos abiertos. |

Todas son de solo lectura. Solo `consultar_trm` sale a internet.

## Uso con Claude Code

Requiere el [SDK de .NET 10](https://dotnet.microsoft.com/download).

```bash
git clone https://github.com/LaskerOne/mcp-tributario-co.git
claude mcp add tributario-co -- dotnet run --project /ruta/a/mcp-tributario-co/src/TributarioCo.Servidor
```

Luego, en Claude Code: *"¿Cuál es el DV del NIT 890.903.938?"* o *"Si me notifican
el 24 de diciembre de 2026, ¿cuándo vencen 10 días hábiles?"*.

Para Claude Desktop u otro cliente MCP, el comando es el mismo:
`dotnet run --project <ruta>/src/TributarioCo.Servidor`, por transporte stdio.

## Arquitectura

```
src/
  TributarioCo.Dominio/    Cálculo puro: sin red, sin reloj, sin dependencias
    Nit.cs  Festivos.cs  Uvt.cs  Trm.cs (puerto IFuenteTrm)
  TributarioCo.Servidor/   Adaptadores: host MCP por stdio y cliente HTTP
    Herramientas.cs        Capa delgada: valida entrada, llama al dominio, traduce errores
    FuenteTrmDatosAbiertos.cs
tests/
  TributarioCo.Pruebas/    xUnit
```

La regla: **ninguna regla tributaria vive en el servidor.** El dominio no sabe que
existe MCP; si mañana el mismo cálculo se expone como API REST o como Lambda, el
dominio no cambia.

## Decisiones

- **Los festivos se calculan, no se guardan en tabla.** Pascua por el algoritmo
  gregoriano y la Ley Emiliani encima. Sirve para cualquier año sin mantenimiento.
  Las pruebas fijan el calendario oficial de 2026 y verifican de 1984 a 2100 que los
  trasladables caigan en lunes.
- **Dos festivos el mismo lunes quedan como uno.** En 2025 el Sagrado Corazón y San
  Pedro cayeron el 30 de junio; la ley no compensa el día. Lo encontró una prueba de
  invariante, no un caso escrito a mano.
- **La UVT solo con resolución definitiva.** La de 2027 está en proyecto
  ($55.673); hasta que la DIAN expida la resolución, el servidor responde que no la
  tiene. Una cifra propuesta servida como oficial es peor que un error.
- **Conversiones de UVT sin redondeo.** Cada norma define cómo redondear su cifra;
  redondear aquí sería decidir por ella.
- **TRM desde datos.gov.co.** Pública, sin llave y en JSON, frente a los servicios
  SOAP del Banco de la República. El dominio la ve como un puerto (`IFuenteTrm`), así
  que cambiar de fuente no toca las herramientas.
- **"Hoy" es hoy en Colombia (UTC-5).** A las 10 p. m. en Bogotá ya es mañana en UTC;
  el reloj se inyecta (`TimeProvider`) y una prueba fija ese caso.
- **El log va a stderr.** En stdio, stdout es el canal del protocolo: un log ahí
  corrompe los mensajes JSON-RPC.
- **Errores que el modelo pueda explicar.** El SDK oculta el mensaje de una excepción
  cualquiera; los errores de entrada se traducen a `McpException` para que el modelo
  sepa qué corregir ("usa el formato AAAA-MM-DD").
- **Sin retención en la fuente, por ahora.** El Consejo de Estado suspendió en mayo de
  2026 los artículos del Decreto 572 de 2025 que cambiaban bases y tarifas, y volvieron
  las anteriores. Una tabla que cambia por auto judicial necesita vigencias por fecha y
  fuente por fila; va en la siguiente fase, no a medias.

## Desarrollo

```bash
dotnet test                          # 43 pruebas
dotnet format --verify-no-changes    # lo mismo que exige el CI
```

El CI (`.github/workflows/calidad.yml`) corre formato, build en Release con los
avisos como errores, y pruebas en cada push y PR. Las acciones están fijadas por SHA
y Dependabot las mantiene al día junto con los paquetes NuGet.

## Hoja de ruta

1. **Fase 1 (esta):** servidor local por stdio, cuatro dominios, pruebas y CI.
2. **Fase 2:** retención en la fuente con vigencias, transporte HTTP, imagen Docker y
   despliegue en AWS.
3. **Fase 3:** autenticación, varios clientes y medición de uso.

## Licencia

MIT. Las cifras salen de fuentes oficiales citadas en cada respuesta, pero este
servidor no reemplaza la asesoría de un contador.
