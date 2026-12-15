# Ecos del Umbral

![Menú Principal — Ecos del Umbral](docs/01_menu_principal.jpg)

**Ecos del Umbral** es un juego 2D Top-Down de puzzles y exploración dimensional desarrollado en **Unity 6 (URP 2D)** para la asignatura **Lenguajes de Programación**.  
El jugador alterna en tiempo real entre dos dimensiones superpuestas —el **Mundo Real** y el **Mundo de los Ecos**— donde el mundo inactivo permanece visible como una silueta fantasma para planificar rutas, mover objetos entre dimensiones, esquivar peligros y resolver acertijos.

---

## Capturas del Juego

<table width="100%">
  <tr>
    <th width="50%">Nivel 1 — <em>El Jardín Olvidado</em> (<code>01_Nivel_Jardin</code>)</th>
    <th width="50%">Nivel 2 — <em>El Observatorio Astral</em> (<code>02_Nivel_Reloj</code>)</th>
  </tr>
  <tr>
    <td width="50%" align="center"><img src="docs/02_nivel_jardin.jpg" alt="Nivel 1 — El Jardín Olvidado" width="100%" /></td>
    <td width="50%" align="center"><img src="docs/03_nivel_observatorio.jpg" alt="Nivel 2 — El Observatorio Astral" width="100%" /></td>
  </tr>
  <tr>
    <th width="50%">Menú Principal (<code>00_MainMenu</code>)</th>
    <th width="50%">Escena Final con Resumen LINQ (<code>03_Final</code>)</th>
  </tr>
  <tr>
    <td width="50%" align="center"><img src="docs/01_menu_principal.jpg" alt="Menú Principal" width="100%" /></td>
    <td width="50%" align="center"><img src="docs/04_escena_final.png" alt="Escena Final" width="100%" /></td>
  </tr>
</table>

---

## Distribución de Roles y Responsabilidades (Grupo de 2)

> Registrado el **14 de diciembre de 2026**.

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

---

## Controles

| Tecla | Acción |
|---|---|
| **`W` `A` `S` `D`** o **Flechas** | Moverse en 8 direcciones |
| **`ESPACIO`** | Cambiar entre **Mundo Real** y **Mundo de los Ecos** |
| **`E`** | Interactuar (recoger objeto, soltar en el mundo activo, colocar en pedestal o abrir puertas con llave) |
| **`R`** | Reiniciar el nivel actual |
| **`ESC`** | Pausar / Reanudar |

### Reglas clave de la mecánica dimensional
- **Silueta fantasma:** Las paredes y elementos del mundo inactivo no desaparecen; bajan su opacidad para que puedas planear cada cruce.
- **Seguridad anti-atasco:** No puedes cambiar de mundo si en tu posición actual hay una pared en la dimensión destino.
- **Inventario de 1 objeto:** El objeto que cargas en la mano **viaja contigo entre dimensiones**. Al soltarlo (`E`), queda anclado en la dimensión que esté activa en ese momento.

---

## Niveles y Mecánicas

### Nivel 1 — *El Jardín Olvidado* (`01_Nivel_Jardin`)
Exterior otoñal cálido (Mundo Real) frente a un bosque bioluminiscente azul/cian (Mundo de los Ecos).  
**Objetivo:** Recuperar **3 Semillas de Luz** en las 3 alas del mapa y colocarlas en los pedestales del Gran Árbol Marchito para hacerlo florecer y abrir el portal al Nivel 2.
- **Ríos y Puentes Fantasma:** Los ríos bloquean el paso en el Mundo Real, pero se convierten en puentes cruzables en el Mundo de los Ecos.
- **Laberintos Alternados:** Muros complementarios entre Real y Ecos que requieren alternar dimensiones en zonas seguras.
- **Placas de Presión Interdimensionales:** Deja una piedra rúnica sobre una placa en el Mundo de los Ecos para abrir y mantener abierta una reja en el Mundo Real (conectadas por un conducto luminoso de energía).
- **Llaves y Puertas Cerradas:** Consigue llaves ocultas en mini-bóvedas para desbloquear santuarios cerrados.
- **Peligros Dimensionales y Derrota:** Esquiva **Esporas Corruptas** (`EsporaCorrupta`) y **Centinelas de Brote** (`CentinelaBrote`) usando la mecánica dimensional. El jugador cuenta con **3 vidas** y un **tiempo límite** por nivel; perder todas las vidas o agotar el tiempo activa la pantalla de Derrota.

### Nivel 2 — *El Observatorio Astral* (`02_Nivel_Reloj`)
Interior de madera y mármol dorado (Mundo Real) frente a un vacío astral morado/magenta (Mundo de los Ecos).  
**Objetivo:** Conseguir las 3 piezas específicas del **Reloj Astral** (**Engranaje**, **Cristal Lunar** y **Péndulo Estelar**) y colocar cada una en su ranura correspondiente para restaurar el reloj y completar el juego.
- **Zonas de Interferencia (`NoShiftZone`):** Áreas con aura roja donde está prohibido cambiar de mundo; debes elegir tu dimensión antes de entrar.
- **Centinelas de Sombra (`ShadowPatrol`):** Orbes oscuros en el Mundo de los Ecos con máquina de estados (`Patrullar`, `Alerta`, `Perseguir`, `Enfriamiento`). Cambia al Mundo Real para esconderte; si te atrapan en Ecos, restan 1 vida, regresas al punto seguro y el objeto que cargabas vuelve a su origen.
- **Péndulo Astral (`PenduloAstral`):** Obstáculo oscilante en el Mundo Real que quita 1 vida al impacto y entra en recarga con una corrutina.
- **Espejos Astrales (`WarpMirror`):** Teletransportadores en el Mundo de los Ecos que conectan cámaras selladas.
- **Puertas Astrales (`LockedDoor`):** Puertas cerradas en el Mundo Real que requieren su llave correspondiente (`Llave de Bronce`, `Llave Astral`) para abrirse.
- **Guardado JSON y Diario de Pausa (`SistemaGuardado`, `DiarioPausa`):** Permite guardar y reanudar la partida desde el menú principal (*Continuar*) con validación de integridad y manejo de excepciones.

---

## Requisitos para Ejecutarlo

- **Unity Editor:** `6000.6.9f1` (Unity 6) con plantilla **2D (URP)**.
- **Unity Hub** instalado (Windows, Linux o macOS).
- **Git** para clonar el repositorio.
- **Entrada:** El proyecto ya viene configurado con `Active Input Handling = Both` (compatible con teclado clásico).

---

## Cómo Abrir y Probar el Juego

1. Clona el repositorio:
   ```bash
   git clone https://github.com/becerrallan/EntreDosMundos.git
   ```
2. Abre **Unity Hub** → **Add** → **Add project from disk** y selecciona la carpeta `EntreDosMundos`.
3. Abre el proyecto con **Unity `6000.6.9f1`** (la primera apertura tardará unos segundos mientras genera la carpeta `Library/`).
4. En la ventana **Project**, abre:
   ```
   Assets/Scenes/00_MainMenu.unity
   ```
5. *(Recomendado)* En la pestaña **Game**, selecciona la relación de aspecto **`16:9 Aspect`** o **`1920x1080`**.
6. Pulsa **Play (▶)** para jugar desde el menú principal, o abre directamente `01_Nivel_Jardin.unity` / `02_Nivel_Reloj.unity` para probar un nivel específico.

> **Nota para desarrolladores:** Si en algún momento necesitas regenerar las 3 escenas, los sprites procedurales o las colisiones desde cero, usa el menú superior de Unity:  
> **`Ecos del Umbral > Construir Juego Completo (3 Escenas + Assets)`**.

---

## Estructura del Proyecto

```text
Assets/
├── Art/
│   ├── Generated/          # Sprites 128x128, UI 9-slice, íconos Sol/Luna y materiales
│   └── Tiles/              # Tile assets para ambos mundos
├── Editor/
│   └── EcosDelUmbralSceneBuilder.cs  # Generador automatizado de escenas y assets
├── Resources/              # Arte de alta resolución (Guardian, MoonGarden, StarArchive, AstralMenu, Diario)
├── Scenes/
│   ├── 00_MainMenu.unity   # Menú principal animado, continuar, selector de nivel, controles y créditos
│   ├── 01_Nivel_Jardin.unity
│   ├── 02_Nivel_Reloj.unity
│   └── 03_Final.unity      # Escena final con resumen LINQ de puntaje, tiempo, vidas y objetos recolectados
├── Scripts/
│   ├── Comun/              # GameManager, RegistroObjeto, IInteractable, WorldManager, PlayerController, GameHUD, FinalSceneUI, audio y VFX
│   ├── Allan/              # Escena 1: PeligroJardinBase, EsporaCorrupta, CentinelaBrote, EstadoEspora, EstadoCentinela, ControladorJardin, PressurePlate, LinkedDoor, TreeBloomVisual
│   └── Bryan/              # Escena 2, LINQ, JSON y visuales: EntidadObservatorioBase, ShadowPatrol, EstadoSombraAstral, PenduloAstral, NoShiftZone, WarpMirror, ClockRestoreVisual, SistemaGuardado, DatosPartida, ResumenEstadisticasLinq, DiarioPausa, StarArchive, MoonGarden, AstralMenu, AstralOption, MenuArtScale, AstralEffects
└── Settings/               # Configuración URP 2D y volumen global de Bloom/Vignette
```

### Layers configuradas
- `Layer 6`: `Player`
- `Layer 7`: `Walls_Real`
- `Layer 8`: `Walls_Echo`
- `Layer 9`: `Interactable`

---

## Cómo Exportar un Ejecutable (Build)

1. En Unity ve a **`File > Build Profiles`** y verifica que las 4 escenas estén en la lista en orden: `00_MainMenu`, `01_Nivel_Jardin`, `02_Nivel_Reloj`, `03_Final`.
2. Selecciona tu plataforma (**Windows**, **Linux** o **WebGL**) y haz clic en **`Build`** eligiendo una carpeta fuera de `Assets/` (por ejemplo `Builds/`).
3. Comprime la carpeta completa generada en un `.zip` para compartirlo.

---

## Créditos y Recursos

- **Programación y diseño:** Allan Becerra y Bryan Grogan.
- **Scripts:** 100 % originales escritos en C# para Unity 6 (URP 2D).
- **Recursos visuales y de audio:** Arte, sprites procedurales y efectos de sonido creados y adaptados específicamente para el proyecto (sin scripts de plantillas externas).
