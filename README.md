# Realidad Aumentada — Actividad 3 (Mixed Reality en Meta Quest 3)

Experiencia de **Realidad Mixta con Passthrough** para **Meta Quest 3**, desarrollada en
**Unity 6** con el **Meta XR All-in-One SDK** y los **Building Blocks** de Meta.

El usuario ve su habitación real a través del *passthrough*; sobre una superficie real
aparecen **dos cubos interactivos**. Si toca **los dos en menos de 3 segundos**, se dispara
una **celebración**: partículas, sonido de éxito y un objeto recompensa que sube y gira.

## Requisitos

- Unity **6000.2.15f1** (Built-in Render Pipeline).
- **Meta XR All-in-One SDK** v201 (`com.meta.xr.sdk.all`) + Oculus XR Plugin.
- **Meta Quest 3** con modo desarrollador activado y una sala escaneada (*Space Setup*).

## Cómo ejecutarlo

1. Abrir la carpeta del proyecto en Unity Hub (Unity 6).
2. Abrir la escena `Assets/Scenes/Main.unity`.
3. Conectar el Quest 3 por USB (con depuración USB activada).
4. Menú **Tools ▸ QuestAR ▸ Build And Run (Quest)** → compila, instala y lanza la app.
   Genera `Builds/RealidadAumentada.apk`.

## Cómo se juega

- Acerca la **mano** o el **mando** a cada cubo para "pulsarlo" (se pone verde, rebota y suena).
- Pulsa **los dos cubos en menos de 3 s** → celebración.
- Botón **A / X** del mando: recoloca los cubos justo delante de ti (red de seguridad).

## Arquitectura (scripts en `Assets/Scripts`)

| Script | Responsabilidad |
|---|---|
| `SurfaceAnchorPlacer` | Coloca el contenido delante del usuario y lo posa sobre la superficie real (raycast de MRUK). |
| `PokeDetector` | Detecta el "toque" por proximidad de manos/mandos. |
| `InteractableButton` | El pulsador: color, escala, *beep* y evento `OnPressed`. |
| `DualTriggerManager` | Lógica central: dispara el evento si se pulsan ambos en ≤ 3 s. |
| `CelebrationController` | Recompensa: partículas, tono de éxito y objeto que sube y gira. |
| `ProceduralTone` | Genera los sonidos (ondas sinusoidales) por código. |

`Assets/Editor/` contiene utilidades de editor que **no entran en la build**:
`SceneWirer` (cablea las referencias de la escena) y `QuestBuilder` (compilación en un clic).

## Nota sobre el uso de IA

Conforme a la normativa de la actividad, la IA se ha utilizado **únicamente como asistente
de código** (todas las funcionalidades implementadas se comprenden y se pueden explicar).
**No se ha usado IA generativa para crear contenido audiovisual**: todo el audio se genera
por código (`ProceduralTone`, ondas seno) y los elementos visuales son primitivas y sistemas
de partículas de Unity.
