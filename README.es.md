![Un juego en el centro de una pantalla de 49 pulgadas, un chat a la izquierda, un navegador a la derecha. Los lados se oscurecen al jugar y se iluminan al mantener una tecla pulsada.](docs/images/demo-en.gif)

# Perkut

[English](README.md) | [Français](README.fr.md) | [Deutsch](README.de.md) | **Español** | [Italiano](README.it.md) | [Lëtzebuergesch](README.lb.md) | [Português](README.pt.md) | [Türkçe](README.tr.md) | [Русский](README.ru.md)

Una pequeña app de Windows para quienes juegan en PC. Hace dos cosas:

- **escanea tu PC** y te enseña lo que cada pieza todavía puede dar,
- en una pantalla ancha, **pone tu juego al tamaño que quieras**, con tus apps al lado.

Gratis, Windows 10 y 11, unos 400 KB, nueve idiomas, sin cuenta.

**[Descargar Perkut Lite](../../releases/latest/download/Perkut-Setup.exe)**, o [probar antes la demo en el navegador](https://dlnklc.github.io/perkut/es/).

## De dónde viene

Tengo una pantalla de 49 pulgadas y quería algo sencillo: Counter-Strike en el centro, Discord a la izquierda, el navegador a la derecha. Windows no sabe hacerlo solo, así que hice una app para eso.

Luego me molestaban los lados encendidos en pleno combate: aprendió a oscurecerlos. Luego quise leer un mensaje sin salir del juego: tuvo una tecla para eso.

Y entonces llegó la pregunta difícil: ¿cómo se ajusta un PC que no conoces? Mis ajustes no son los tuyos. Por eso aquí no hay una lista de trucos milagrosos. Perkut compara cada pieza de tu PC con lo que sabe hacer y te enseña la diferencia.

## El escaneo

![El escaneo de un PC de ejemplo, con los puntos por mejorar ordenados por efecto](docs/images/scan-es.webp)

Una barra por punto. Cuanto más ancha, más cuenta en el juego. Cuanto más alta, mejor se aprovecha la pieza.

Busca cosas que se pueden pasar por alto durante años:

- una pantalla de 165 Hz que se quedó en 60
- el cable de la pantalla conectado a la placa base en vez de a la tarjeta gráfica
- memoria que va más lenta de lo que pagaste, o un solo módulo
- una tarjeta gráfica atascada en cuatro líneas por culpa de su ranura
- el juego en el disco duro, con un SSD justo al lado
- un portátil que abre el juego en el chip gráfico equivocado

Cada punto trae su motivo, los pasos y, cuando existe, un botón que abre la página correcta de Windows. El escaneo solo lee: no cambia nada, y el resultado se queda en tu PC.

<details>
<summary>Todo lo que mira</summary>

| Pieza | Puntos |
|---|---|
| Pantalla | Frecuencia, conexión a la tarjeta correcta, G-SYNC o FreeSync |
| Tarjeta gráfica | Antigüedad del controlador, ranura, Resizable BAR, programación por hardware, modo de energía de NVIDIA, chip que elige Windows en un portátil |
| Procesador | Modo de energía, velocidad máxima, frenazos |
| Memoria | Cantidad, velocidad, doble canal, archivo de paginación |
| Discos | Windows y juegos en un SSD, espacio libre, salud |
| Red | Cable o Wi-Fi, velocidad del cable, respuesta del router |
| Windows | Modo de juego, juegos en ventana, grabación continua, teclas especiales, último reinicio, sugerencias |
| Programas abiertos | Procesador y memoria libres antes de jugar, programas al inicio |

</details>

**Copiar como imagen** convierte el resultado en una imagen que puedes pegar donde quieras: en un foro, en Discord o aquí, para informar de un problema.

## Tu juego en una pantalla ancha

![La página de un juego, con la pantalla dibujada a escala: Discord a la izquierda, el juego en el centro, un navegador a la derecha](docs/images/jeu-es.webp)

Elige un tamaño o arrastra los bordes del juego en el dibujo de tu pantalla. Di qué quieres a cada lado. Cuando se abre el juego, todo se coloca, pero solo las apps que ya tienes abiertas.

Counter-Strike 2, League of Legends y Valorant se ajustan solos. Con los demás juegos, Perkut te dice qué elegir en sus opciones y luego coloca la ventana. Mientras apuntas, el ratón no puede salirse de la ventana. En los menús está libre, para que puedas usar las apps de al lado. Un juego que tiene que ir a pantalla completa puede seguir así, sin bordes: tus apps aparecen entonces por encima con una tecla o con Alt+Tab.

También tienes el tiempo de juego de la semana, un aviso para descansar, una pausa para Wallpaper Engine y un modo que cuida las pantallas OLED. Y si le das una imagen tuya, la app toma sus colores.

## Perkut Pro, en desarrollo

![Vista previa de un informe de partida: cinco tirones de Internet, uno del PC, uno del juego](docs/images/bilan-es.webp)

Sigo trabajando en Pro: todavía no hay nada que descargar. Lo que añadirá:

- Un clic para ajustar lo que ha encontrado el escaneo, y otro para dejarlo todo como antes.
- De dónde viene cada tirón: el PC, el router, Internet o el propio juego, con la hora.
- Un panel al lado del juego, nunca encima: imágenes por segundo, temperatura, memoria, red.
- Los programas que trabajan de fondo se frenan mientras juegas y luego vuelven a lo suyo.
- Limpieza del disco, incluidos los juegos que ya no abres y lo que ocupan.

Su código no será público. Cuando esté terminada, pienso venderla. Lite seguirá siendo gratis, con su código. Si quieres saber cuándo está lista Pro, sigue este repositorio con «Watch».

## Lo que no hará

- Prometerte un número de imágenes por segundo.
- Decirte que quites el antivirus, el cortafuegos o las actualizaciones de Windows.
- Instalar un controlador, engancharse a tu juego, leer su memoria ni enviar teclas o clics por ti. Ni siquiera abre los programas de los juegos de Riot ni los de un antitrampas. Aun así, solo Valve, Riot y los demás deciden qué aceptan: no puedo prometer nada en su nombre. Riot no ha revisado Perkut.
- Seguirte. Sin cuenta, sin anuncios, sin seguimiento.

Nunca pide permisos de administrador.

## Instalarla

1. Descarga **[Perkut-Setup.exe](../../releases/latest/download/Perkut-Setup.exe)** y ábrelo.
2. Windows dirá que «protegió su PC», porque la app no está firmada. Un certificado cuesta dinero y este proyecto no da ninguno. Haz clic en **Más información** y luego en **Ejecutar de todas formas**. Si prefieres comprobarlo antes, GitHub muestra el SHA-256 de cada archivo en la [página de la versión](../../releases/latest): compáralo con `Get-FileHash Perkut-Setup.exe`
3. Haz clic en **Escanear mi PC** y empieza por los puntos de arriba.

Para quitarla, usa la lista de aplicaciones instaladas de Windows.

## Qué se ha probado y qué no

Mi propio PC, con Windows 11 y una pantalla de 49 pulgadas. Y un Windows recién instalado, donde una versión anterior, la 1.1, se instaló, se usó y se quitó.

Los portátiles, las tarjetas AMD e Intel y las demás pantallas solo se han comprobado en simulación. Ahí es donde espero sorpresas. Si el escaneo se equivoca con tu PC, dímelo: es lo más útil que puedes hacer por este proyecto. En la app, **Ajustes > Informar** prepara el mensaje con los datos de tu PC. Tú lo lees y lo envías aquí. También puedes [escribirlo tú](../../issues/new/choose), en español.

<details>
<summary><b>Lo que escribe en tu PC, y cómo deshacerlo</b></summary>

| Ajuste | Dónde | Cómo volver atrás |
|---|---|---|
| Tamaño de Counter-Strike 2 | Opciones de lanzamiento de Steam, sin tocar las tuyas: `-sw -w 2560 -h 1440 -x 1280 -y 0` | Se guarda una copia de `localconfig.vdf` al lado |
| Tamaño de League of Legends | `Width`, `Height` y `WindowMode` en `game.cfg` | Elegir otro tamaño |
| Tamaño de Valorant | Las líneas de pantalla de `GameUserSettings.ini` | Elegir otro tamaño. Se guarda una copia del archivo al lado |
| Inicio con Windows | Aplicaciones de inicio de tu cuenta | Un botón en la app |

Las ventanas de tu juego y de tus apps solo se mueven, el ratón solo se retiene en el juego mientras juegas y los lados oscuros son ventanas negras puestas delante. No hay nada que deshacer.

El escaneo hace ping a tu router. La app pregunta a GitHub una vez al día si hay una versión más nueva. Es todo lo que sale solo de tu PC: un aviso solo abre tu navegador, y no se envía nada hasta que lo envías allí. Los ajustes y el registro están en `%APPDATA%\Perkut`.

</details>

## El código

C# y Windows Forms, sin ninguna biblioteca. Se compila con el compilador que trae Windows: mira [CONTRIBUTING](.github/CONTRIBUTING.md) (en inglés). Los nombres y los comentarios están en francés.

Los textos de cada idioma están en [langues](langues), un archivo sencillo por idioma. Las traducciones se han hecho con una IA: si una frase suena mal, corrígela ahí o [dímelo](../../issues/new/choose).

La hago con ayuda de una IA y lo pruebo todo en mi PC. El código está abierto para que puedas leer lo que hace en vez de creerme.

## Licencia

Lite está bajo la [GPL 3](LICENSE): puedes leer, cambiar y compartir el código, siempre que tu versión siga abierta con la misma licencia. El nombre y el logo de Perkut quedan reservados. Las fuentes de la web tienen [su propia licencia](docs/polices).

Perkut es un proyecto independiente, sin relación con Valve, Riot Games, Discord, Google, NVIDIA, Microsoft, Intel, AMD ni las demás marcas citadas. Sus nombres pertenecen a sus dueños.

Perkut isn't endorsed by Riot Games and doesn't reflect the views or opinions of Riot Games or anyone officially involved in producing or managing Riot Games properties. Riot Games, and all associated properties are trademarks or registered trademarks of Riot Games, Inc.
