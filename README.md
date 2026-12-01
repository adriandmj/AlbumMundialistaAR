# Álbum Mundialista AR

Aplicación móvil de **realidad aumentada** para Android que convierte las estampas del álbum de la Copa Mundial 2026 en una experiencia 3D interactiva. Al apuntar la cámara a una estampa, la aplicación la reconoce y despliega sobre ella una ficha holográfica del jugador, un minijuego de penales y la reconstrucción 3D de una jugada.

Proyecto final de la materia **Computer Graphics**, Escuela Superior de Cómputo (ESCOM), Instituto Politécnico Nacional.

**Autor:** Miguel Jaime Adrián David · Grupo 6CV3 · Diciembre 2026

![Ficha holográfica sobre una estampa](docs/img/res_ficha.png)

## Funcionalidades

| Modo | Descripción | Técnicas de graficación |
|---|---|---|
| **Ficha holográfica** | Datos del jugador anclados a la estampa, con efecto holográfico | Seguimiento de imágenes, transformación MVP explícita, shader HLSL con Fresnel, iridiscencia y normal mapping |
| **Radar de estadísticas** | Gráfica 3D con forma distinta para cada jugador | Malla procedural con extrusión, coordenadas polares |
| **Menú 3D** | Botones flotantes junto a la ficha | Raycasting (des-proyección de la pantalla a un rayo 3D) |
| **Minijuego de penales** | Tiro con swipe, efecto y portero en movimiento | Tiro parabólico, colisiones AABB, texturas procedurales |
| **Reconstrucción de jugadas** | Trayectoria 3D del balón sobre la estampa, con control del parámetro t | Curvas de Bézier, algoritmo de De Casteljau, estela y partículas |

![Radares de tres jugadores](docs/img/res_radares.png)

<p align="center">
  <img src="docs/img/res_jugada.png" alt="Reconstrucción de la jugada con Bézier" width="48%">
  <img src="docs/img/res_penales.png" alt="Minijuego de penales" width="40%">
</p>

## Tecnologías

- **Unity 6.6** (6000.6.9f1) con **Universal Render Pipeline (URP)**
- **AR Foundation 6** y **Google ARCore XR Plugin**
- **C#** (lógica) y **HLSL** (shader propio)
- Input System, TextMesh Pro y uGUI
- Probado en **Samsung Galaxy S25 Ultra** (Android 16)

## Arquitectura

![Arquitectura por capas](docs/img/arquitectura.png)

## Estructura del proyecto

```
Assets/
├── Estampas/      Imágenes de referencia, biblioteca de imágenes y prefab ContenidoEstampa
├── Resources/     jugadores.json (datos, estadísticas y puntos de control de cada jugada)
├── Scenes/        SampleScene (escena principal)
├── Scripts/       12 scripts en C#
└── Shaders/       HologramaFicha.shader y materiales
```

| Script | Responsabilidad |
|---|---|
| `DetectorEstampas.cs` | Eventos de seguimiento de imágenes y visibilidad |
| `BaseJugadores.cs` | Carga del JSON de jugadores |
| `FichaJugador.cs` | Ficha del jugador y cambio entre modos |
| `AparicionSuave.cs` | Animación de aparición con smoothstep |
| `RadarProcedural.cs` | Malla procedural del radar |
| `EntradaTactil.cs` | Lectura de toques (teléfono) y clics (editor) |
| `SelectorBotones.cs`, `BotonAR.cs` | Raycasting y botones 3D |
| `MinijuegoPenales.cs` | Minijuego de penales 2D |
| `ReproductorJugada.cs`, `ControlJugadaUI.cs` | Curvas de Bézier, De Casteljau y panel de control |
| `UIFabrica.cs` | Interfaz 2D y texturas procedurales generadas por código |

## Estampas incluidas

| Código | Jugador | Selección |
|---|---|---|
| ALG16 | Saïd Benrahma | Argelia |
| BEL16 | Jérémy Doku | Bélgica |
| USA7 | Antonee Robinson | Estados Unidos |
| URU7 | Mathías Olivera | Uruguay |
| POR14 | João Neves | Portugal |

## Cómo compilar

1. Clonar el repositorio:
   ```bash
   git clone https://github.com/adriandmj/AlbumMundialistaAR.git
   ```
2. En **Unity Hub**: *Add → Add project from disk* y seleccionar la carpeta.
3. Abrir con **Unity 6.6** y el módulo **Android Build Support** (OpenJDK, Android SDK y NDK). La primera apertura tarda unos minutos mientras se regenera la carpeta `Library`.
4. Abrir `Assets/Scenes/SampleScene`.
5. *File → Build Profiles → Android → Switch Platform*.
6. Conectar un teléfono Android compatible con ARCore, con depuración USB activada, y presionar **Build And Run**.

## Uso

1. Colocar la estampa sobre una superficie plana, con buena luz, y apuntar la cámara.
2. Aparece la ficha del jugador. Rodéala con el teléfono para ver el efecto holográfico.
3. Tocar **PENALES** para jugar: deslizar el dedo hacia la portería (curvar el trazo da efecto).
4. Tocar **JUGADA** para ver la reconstrucción 3D. Arrastrar la barra para controlar el parámetro t.

## Notas

- Las estadísticas son valores estimados y las jugadas son recreaciones ilustrativas.
- Proyecto académico sin fines comerciales. Las imágenes de las estampas pertenecen a sus respectivos titulares (Panini y FIFA).
