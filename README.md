# Ecos del Umbral

Materia: Lenguajes de Programación | Periodo: 2026-2 | Estado: Completado

**Ecos del Umbral** es un juego 2D *Top-Down* de acertijos y exploración dimensional desarrollado en **Unity 6 (URP 2D)** y **C#**. El jugador alterna en tiempo real entre dos dimensiones superpuestas —el **Mundo Real** y el **Mundo de los Ecos**— donde el mundo inactivo permanece visible como una silueta fantasma para planificar rutas, mover objetos entre dimensiones, esquivar peligros y resolver acertijos.

## Equipo de trabajo

- [Allan Becerra](https://github.com/becerrallan)
- [Bryan Grogan](https://github.com/BryanGrogan24)

## Capturas / Demo

![Menú Principal — Ecos del Umbral](docs/screenshots/main.jpg)

<table width="100%">
  <tr>
    <th width="50%">Nivel 1 — <em>El Jardín Olvidado</em> (<code>01_Nivel_Jardin</code>)</th>
    <th width="50%">Nivel 2 — <em>El Observatorio Astral</em> (<code>02_Nivel_Reloj</code>)</th>
  </tr>
  <tr>
    <td width="50%" align="center"><img src="docs/screenshots/nivel-jardin.jpg" alt="Nivel 1 — El Jardín Olvidado" width="100%" /></td>
    <td width="50%" align="center"><img src="docs/screenshots/nivel-observatorio.jpg" alt="Nivel 2 — El Observatorio Astral" width="100%" /></td>
  </tr>
  <tr>
    <th width="50%">Menú Principal (<code>00_MainMenu</code>)</th>
    <th width="50%">Escena Final con Resumen LINQ (<code>03_Final</code>)</th>
  </tr>
  <tr>
    <td width="50%" align="center"><img src="docs/screenshots/main.jpg" alt="Menú Principal" width="100%" /></td>
    <td width="50%" align="center"><img src="docs/screenshots/escena-final.png" alt="Escena Final" width="100%" /></td>
  </tr>
</table>

> [Portafolio principal](https://becerrallan.github.io)

## Funcionalidad

- [x] Mecánica principal de cambio dimensional en tiempo real (Mundo Real ↔ Mundo de los Ecos) con siluetas fantasma, seguridad anti-atasco e interfaz común `IInteractable` ([Commit `74bb081`](https://github.com/becerrallan/EntreDosMundos/commit/74bb081))
- [x] Menú animado del Reloj Astral con selección de nivel, controles, créditos y rediseño visual de ambos niveles integrado mediante Pull Requests ([PR #2](https://github.com/becerrallan/EntreDosMundos/pull/2))
- [x] `GameManager` persistente basado en eventos (`OnVidasCambiadas`, `OnPuntajeCambiado`, `OnTiempoCambiado`, `OnDerrota`) acoplado a `GameHUD` y peligros con herencia, máquinas de estado y corrutinas en Nivel 1 ([Commit `0b0c6c7`](https://github.com/becerrallan/EntreDosMundos/commit/0b0c6c7))
- [x] Peligros del Observatorio (`ShadowPatrol`, `PenduloAstral`), diario de pausa, resumen estadístico con LINQ y persistencia de partidas en JSON con manejo de excepciones ([PR #3](https://github.com/becerrallan/EntreDosMundos/pull/3))

## Tecnologías

`C#` | `Unity 6 (URP 2D)` | `HLSL / ShaderLab` | `LINQ / JSON`

## Ejecución

```bash
# Instrucciones paso a paso
git clone https://github.com/becerrallan/EntreDosMundos.git
cd EntreDosMundos

# 1. Abrir Unity Hub -> Add -> Add project from disk -> seleccionar EntreDosMundos
# 2. Abrir con Unity Editor 6000.6.9f1 (plantilla 2D URP)
# 3. Abrir Assets/Scenes/00_MainMenu.unity y pulsar Play (▶)
```

### Requisitos previos

- **Unity Editor:** `6000.6.9f1` (Unity 6) con plantilla **2D (URP)**.
- **Unity Hub** instalado (Windows, Linux o macOS).
- **Entrada:** configurado con `Active Input Handling = Both` (compatible con teclado clásico).
- *(Recomendado)* En la pestaña **Game**, usar relación de aspecto `16:9 Aspect` o `1920x1080`.

> **Nota para desarrolladores:** Si necesitas regenerar las escenas, sprites procedurales o colisiones desde cero, usa el menú de Unity **`Ecos del Umbral > Construir Juego Completo (3 Escenas + Assets)`**.

## Métricas de Progreso

| Indicador | Valor |
|---|---|
| Commits totales | 15 |
| Issues/PRs fusionados | 0 / 3 ([PR #1](https://github.com/becerrallan/EntreDosMundos/pull/1), [PR #2](https://github.com/becerrallan/EntreDosMundos/pull/2), [PR #3](https://github.com/becerrallan/EntreDosMundos/pull/3) integrados en `main`) |
| Cobertura de pruebas | Validación funcional completa en Unity Play Mode (2 niveles, menús, derrota, guardado/carga JSON y resumen LINQ) |
| Última actualización | 2026-12-17 |

## Reflexión y Aprendizajes

- **Habilidades desarrolladas:** Arquitectura modular orientada a objetos en C# sobre Unity 6 (URP 2D), diseño de contratos mediante interfaces (`IInteractable`), desacoplamiento de UI y lógica mediante eventos, programación asíncrona con corrutinas, consultas declarativas con LINQ, persistencia en JSON con manejo de excepciones y colaboración en equipo mediante ramas y Pull Requests.
- **Qué funcionó bien:** Dividir los scripts claramente por carpetas (`Comun`, `Allan`, `Bryan`) junto con una interfaz compartida (`IInteractable`) y un `GameManager` basado en eventos permitió desarrollar ambos niveles en paralelo sin conflictos de fusión al integrar mediante Pull Requests.
- **Qué se podría mejorar:** Agregar pruebas automatizadas con Unity Test Framework (EditMode y PlayMode) para validar las transiciones de estados, el cálculo LINQ y la serialización JSON, además de exportar un build jugable en WebGL para demo directa desde el navegador.
- **Conceptos clave aplicados de la materia:** Encapsulamiento y propiedades validadas, herencia y polimorfismo (`abstract`/`virtual`/`override`), interfaces, enumeraciones y máquinas de estado (`enum` + `switch`), delegados y eventos, corrutinas (`IEnumerator`), colecciones genéricas con expresiones lambda/LINQ y manejo de excepciones (`try/catch`).

---

## Distribución de Roles y Responsabilidades (Grupo de 2)

| Rol | Integrante | Escena individual | Conceptos de grupo asignados | Carpeta de scripts |
|---|---|---|---|---|
| **Estudiante A** | **Allan Becerra** | `01_Nivel_Jardin` (*El Jardín Olvidado*) | `GameManager` con eventos (`5`) + Interfaz común `IInteractable` (`3`) + `GameHUD` global | `Assets/Scripts/Allan/` y `Assets/Scripts/Comun/` |
| **Estudiante B** | **Bryan Grogan** | `02_Nivel_Reloj` (*El Observatorio Astral*) | Colecciones genéricas y consultas LINQ (`7`) + Guardado JSON con `try/catch` (`8`) | `Assets/Scripts/Bryan/` |
| **Todos** | **Allan Becerra y Bryan Grogan** | `00_MainMenu` y `03_Final` | Integración de escenas, créditos, pruebas y build final | `Assets/Scripts/Comun/` |

### Evidencia de los 8 conceptos de programación

| # | Concepto | Alcance | Dónde está implementado |
|---|---|---|---|
| 1 | Clases, encapsulamiento y propiedades validadas | Individual | Escena 1: `GameManager`, `RegistroObjeto`, `PeligroJardinBase`, `EsporaCorrupta`, `CentinelaBrote` · Escena 2: `EntidadObservatorioBase` (`Alcance`), `DatosPartida` (`EsValida`) |
| 2 | Herencia y polimorfismo (`abstract`/`virtual` + `override`) | Individual | Escena 1: `PeligroJardinBase` → `EsporaCorrupta` y `CentinelaBrote` · Escena 2: `EntidadObservatorioBase` → `ShadowPatrol` y `PenduloAstral` |
| 3 | Interfaces | Grupo | `IInteractable` implementada por `CarryableItem`, `GoalPedestal`, `LockedDoor` y `WarpMirror` |
| 4 | Enumeraciones y máquina de estados (`enum` + `switch`) | Individual | Escena 1: `EstadoEspora` (`EsporaCorrupta`) y `EstadoCentinela` (`CentinelaBrote`) · Escena 2: `EstadoSombraAstral` (`ShadowPatrol`) |
| 5 | Eventos y delegados en `GameManager` + HUD | Grupo | `GameManager` (`OnVidasCambiadas`, `OnPuntajeCambiado`, `OnTiempoCambiado`, `OnDerrota`) suscritos en `GameHUD` (`OnEnable`/`OnDisable`) |
| 6 | Corrutinas (`IEnumerator` + `yield return`) | Individual | Escena 1: `PeligroJardinBase`, `EsporaCorrupta`, `CentinelaBrote`, `GameManager` · Escena 2: `PenduloAstral` (`Recargar`) y `ClockRestoreVisual` |
| 7 | Colecciones genéricas y lambdas (LINQ) | Grupo | `ResumenEstadisticasLinq` (`Where`, `OrderByDescending`, `ThenBy`, `Sum`, `GroupBy`, `Select`) sobre `GameManager.ObjetosRecolectados`, mostrado en `03_Final` |
| 8 | Persistencia JSON y manejo de excepciones | Grupo | `SistemaGuardado` + `DatosPartida` (`JsonUtility` + `File` + `try/catch`) conectado a `GameManager`, al Diario de Pausa (`DiarioPausa`) y al botón *Continuar* en `AstralMenu` |

## Controles

| Tecla | Acción |
|---|---|
| **`W` `A` `S` `D`** o **Flechas** | Moverse en 8 direcciones |
| **`ESPACIO`** | Cambiar entre **Mundo Real** y **Mundo de los Ecos** |
| **`E`** | Interactuar (recoger objeto, soltar en el mundo activo, colocar en pedestal o abrir puertas con llave) |
| **`R`** | Reiniciar el nivel actual |
| **`ESC`** | Pausar / Reanudar |

### Reglas clave de la mecánica dimensional

- **Silueta fantasma:** Las paredes y elementos del mundo inactivo bajan su opacidad para planificar cada cruce.
- **Seguridad anti-atasco:** No puedes cambiar de mundo si en tu posición actual hay una pared en la dimensión destino.
- **Inventario de 1 objeto:** El objeto en mano viaja contigo entre dimensiones y queda anclado en la dimensión activa al soltarlo (`E`).

## Niveles y Mecánicas

### Nivel 1 — *El Jardín Olvidado* (`01_Nivel_Jardin`)
Exterior otoñal cálido (Mundo Real) frente a un bosque bioluminiscente azul/cian (Mundo de los Ecos). Recupera **3 Semillas de Luz** para hacer florecer el Gran Árbol Marchito y abrir el portal al Nivel 2, esquivando **Esporas Corruptas** (`EsporaCorrupta`) y **Centinelas de Brote** (`CentinelaBrote`) con ríos/puentes fantasma, laberintos alternados y placas de presión interdimensionales.

### Nivel 2 — *El Observatorio Astral* (`02_Nivel_Reloj`)
Interior de madera y mármol dorado (Mundo Real) frente a un vacío astral morado/magenta (Mundo de los Ecos). Reúne las 3 piezas del **Reloj Astral** (**Engranaje**, **Cristal Lunar** y **Péndulo Estelar**) sorteando zonas de interferencia (`NoShiftZone`), **Centinelas de Sombra** (`ShadowPatrol`), **Péndulo Astral** (`PenduloAstral`), espejos (`WarpMirror`) y puertas cerradas (`LockedDoor`), con guardado JSON desde el Diario de Pausa.

## Estructura del Proyecto

```text
Assets/
├── Art/                    # Sprites 128x128, UI 9-slice, íconos y tile assets
├── Editor/                 # EcosDelUmbralSceneBuilder.cs (generador de escenas y assets)
├── Resources/              # Arte de alta resolución
├── Scenes/                 # 00_MainMenu, 01_Nivel_Jardin, 02_Nivel_Reloj, 03_Final
├── Scripts/
│   ├── Comun/              # GameManager, IInteractable, WorldManager, PlayerController, GameHUD, audio y VFX
│   ├── Allan/              # Escena 1: PeligroJardinBase, EsporaCorrupta, CentinelaBrote, placas y puertas
│   └── Bryan/              # Escena 2: EntidadObservatorioBase, ShadowPatrol, PenduloAstral, LINQ y JSON
└── Settings/               # Configuración URP 2D y volumen global
docs/
└── screenshots/            # Capturas de menú, niveles y escena final
```

### Layers configuradas
- `Layer 6`: `Player` · `Layer 7`: `Walls_Real` · `Layer 8`: `Walls_Echo` · `Layer 9`: `Interactable`

## Cómo Exportar un Ejecutable (Build)

1. En Unity ve a **`File > Build Profiles`** y verifica el orden de las 4 escenas: `00_MainMenu`, `01_Nivel_Jardin`, `02_Nivel_Reloj`, `03_Final`.
2. Selecciona tu plataforma (**Windows**, **Linux** o **WebGL**) y haz clic en **`Build`** eligiendo una carpeta fuera de `Assets/` (por ejemplo `Builds/`).
