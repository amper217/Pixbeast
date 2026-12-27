# Pixbeast

Una mascota en pixel art que vive sobre la barra de tareas de Windows: nace de un huevo, evoluciona según cómo la cuides y pelea en tu escritorio.

English: [README.en.md](README.en.md)

![Doce criaturas de Pixbeast animadas: Brasito, Dracoryx, Aurodrake, Aletín, Corálix, Marenova, Hojito, Silvacorn, Gaialith, Voltín, Truenox y Zenitron](docs/capturas/criaturas.gif)

## Qué es

Pixbeast es una criatura de 16 bits que camina sobre la barra de tareas mientras trabajas. Le das de comer, juegas con ella, la curas y la mandas a dormir. Si la cuidas bien, evoluciona por la rama buena; si no, por la oscura.

Lo que la hace especial:

- **Criaturas originales.** 4 líneas (Fuego, Agua, Planta y Tormenta) y 32 formas, todas diseñadas para este proyecto.
- **Peleas en el escritorio.** A veces llega volando una criatura salvaje y pelean por toda la pantalla: combos, agarres, proyectiles y daño que se ve.
- **Carreras sobre la barra de tareas.** A ratos corre sola y brinca obstáculos, o vuela entre las nubes esquivando pájaros y rayos.
- **Minijuegos con récord.** La **Carrera** y el **Vuelo**, cada uno en su ventana, y la **Resortera**, que sale sobre la barra de tareas: jalas a tu mascota hacia atrás y la lanzas contra dianas y castillos de bloques.
- **Batallas por turnos.** 16 ataques y un set de hasta 4 que tú armas, con ventaja elemental.
- **Colección.** Cría varias: hasta 8 descansan en la reserva, y un álbum guarda las 32 formas.
- **Ligera.** En reposo usa de 5 a 9 MB de RAM según el Administrador de tareas, y nada de CPU mientras juegas o ves un video en pantalla completa (se esconde sola).

![Pelea en el escritorio entre Solarion y Dracoryx: ataques de fuego, golpes y choque](docs/capturas/pelea.png)

## Descargar e instalar

**[⬇ Descargar Pixbeast-Setup.exe](https://github.com/amper217/Pixbeast/releases/latest/download/Pixbeast-Setup.exe)** · Windows 10 u 11

1. Da doble clic en `Pixbeast-Setup.exe`.
2. Da clic en **Instalar**. Listo: tu mascota aparece en tu escritorio.

<img src="docs/capturas/instalador.png" alt="El instalador de Pixbeast con el botón Instalar" width="436">

- **Si Windows dice "Windows protegió tu PC":** da clic en **Más información** y luego en **Ejecutar de todas formas**. Sale porque Pixbeast es un proyecto libre y su programa no tiene firma digital de pago; el código completo está aquí para que cualquiera lo revise.
- Se instala en tu usuario (no pide permisos de administrador), en el menú Inicio y, si quieres, en el inicio de Windows.
- **Actualizar:** baja el instalador nuevo y vuelve a correrlo; tu mascota se conserva. O enciende **Ajustes > Actualizar solo** y se actualiza sin que hagas nada.
- **Desinstalar:** en Windows, **Configuración > Aplicaciones**, busca **Pixbeast** y da clic en **Desinstalar**. Te pregunta si también quieres borrar tu mascota.

<details>
<summary>Instalación manual con el zip (si prefieres no usar el instalador)</summary>

1. En [Releases](https://github.com/amper217/Pixbeast/releases) baja `Pixbeast-<versión>.zip`. Recomendado: clic derecho en el zip > **Propiedades** > marca **Desbloquear**.
2. Descomprímelo en una carpeta fija, por ejemplo **Documentos** (no en Descargas: tu partida se guarda en esa carpeta).
3. Clic derecho en `instalar_mascota.ps1` > **Ejecutar con PowerShell**. Si no aparece, abre PowerShell en la carpeta y escribe:
   ```powershell
   powershell -ExecutionPolicy Bypass -File .\instalar_mascota.ps1
   ```
   Si el script no corre o avisa que viene de Internet: `Get-ChildItem -Recurse | Unblock-File` y vuelve a correrlo.
4. Para desinstalar: clic derecho en `desinstalar_mascota.ps1` > **Ejecutar con PowerShell** (no borra la carpeta ni tu partida).

**Si ya usabas DeskPet:** copia lo que viene dentro de la carpeta `Pixbeast` del zip a tu carpeta de DeskPet (donde está tu `mascota.txt`) y corre ahí `instalar_mascota.ps1`.
</details>

## Cómo se juega

**La primera vez** eliges entre 3 huevos de elementos al azar (Fuego, Agua, Planta o Tormenta). Si cierras sin elegir, sale uno de los 3.

![La pantalla "Elige tu huevo" con los huevos Brasa, Marea y Tormenta](docs/capturas/huevos.png)

### Su menú

**Haz clic en la mascota** para abrir su menú. Arriba van las cosas para cuidarla y abajo las de jugar. **Limpiar** y **Curar** solo aparecen cuando hacen falta.

<img src="docs/capturas/menu.png" alt="Menú de la mascota con hambre, ánimo, energía y las acciones" width="318">

| Opción | Qué hace |
|---|---|
| Comer | Hambre +25, peso +1 |
| Golosina | Ánimo +20, hambre +5, peso +2 |
| Jugar | Ánimo +15, gasta energía y a veces baja de peso |
| Dormir / Despertar | Apaga o prende la luz |
| Limpiar | Quita todas las popós (solo si hay). También puedes darle clic a una sola |
| Curar | Solo cuando está enferma |
| Batalla | Pelea por turnos contra una criatura salvaje (necesita 20 de energía y no estar enferma) |
| Duelo aéreo | Llama a una criatura salvaje y pelean en el escritorio |
| Carrera | Minijuego: corre y brinca obstáculos |
| Vuelo | Minijuego: aletea entre columnas de roca |
| Resortera | Minijuego en el escritorio: lánzala contra dianas y castillos de bloques |
| Colección | Tu equipo, la reserva, huevos nuevos y el álbum de las 32 formas. Desde ahí también armas su set de **Ataques** |

**Ponerle nombre:** haz clic en su nombre, arriba del menú (el que tiene el lápiz ✎). Puedes escribir el que quieras, hasta 14 letras. Lo conserva aunque evolucione, y si lo dejas vacío vuelve a llamarse como su especie.

### Ícono junto al reloj

Pixbeast tiene su ícono en la bandeja (la flecha junto al reloj), con la figura de tu especie. Cambia solo cuando tu mascota nace, evoluciona o cambias de mascota del equipo. Con un clic abre este menú:

<img src="docs/capturas/bandeja.png" alt="Menú del ícono junto al reloj: abrir su menú, ocultar, ajustes y apagar" width="234">

| Opción | Qué hace |
|---|---|
| Abrir su menú | El mismo menú que al darle clic |
| Ocultar 1 hora / Mostrar a Pixbeast | La esconde o la trae de vuelta |
| Ajustes... | Abre la ventana de ajustes (abajo) |
| Apagar Pixbeast | Guarda y la cierra. Para abrirla otra vez, búscala en Inicio |

### Ajustes

De arriba abajo, las mismas criaturas con los estilos **Pixel**, **Suave** y **HD** (el que viene por defecto):

<img src="docs/capturas/estilos.png" alt="Seis criaturas con los estilos Pixel, Suave y HD" width="864">

<img src="docs/capturas/ajustes.png" alt="Ventana de ajustes con interruptores, los deslizadores de Tamaño y Transparencia y las opciones para respaldar y recuperar la mascota" width="317">

| Ajuste | Qué hace |
|---|---|
| Peleas al azar | Sí / No: si llegan salvajes solas |
| Frases de ánimo | Sí / No: si te dice frases de ánimo sola |
| Carreras solas | Sí / No: si a ratos corre o vuela por su cuenta |
| Estilo | **HD** (por defecto): las criaturas con todo el detalle de su dibujo original. **Suave**: el sprite de 32×32 con las escaleras de píxeles redondeadas. **Pixel**: como un juego de 16 bits. Cambia al momento |
| Tamaño | Deslizador: Chica, Normal, Grande, Grande+ o Gigante. Cambia al momento, también en una pelea. Si estaba corriendo o volando, termina la carrera (si iba arriba, cae) |
| Transparencia | Deslizador de 0 a 70 %. Se aplica al momento a la mascota, sus popós y la pelea en curso |
| Iniciar con Windows | Sí / No (solo renombra el acceso de la carpeta Inicio) |
| Actualizar solo | **No** de inicio. Con **Sí**, una vez al día le pregunta a GitHub si hay una versión nueva de Pixbeast y, si la hay, la instala sola cuando no estás peleando ni corriendo, y se reinicia. Solo instala versiones **firmadas por el autor** (ver [Actualizaciones seguras](#actualizaciones-seguras)). Tu partida no se toca y la versión anterior queda como `Pixbeast_anterior.exe` |
| Respaldar mi mascota... | Guarda tu partida (mascota, reserva y récords) en un solo `.zip` donde tú digas: una USB, OneDrive o Google Drive. Ver [Respaldar antes de formatear](#respaldar-antes-de-formatear-o-cambiar-de-pc) |
| Recuperar un respaldo... | Elige un respaldo `.zip` (o el `mascota.txt` de una carpeta de Pixbeast copiada a mano), te dice qué mascota trae y, si confirmas, la pone en lugar de la de ahora y Pixbeast se vuelve a abrir |
| Abrir su carpeta | Abre la carpeta de Pixbeast |

Los deslizadores se mueven con clic, arrastrando, con la rueda del mouse o con las flechas ← → (con el mouse encima). Los ajustes se guardan en `ajustes.txt`.

### Su día

- El hambre se vacía en unas 3 horas y media, y el ánimo en unas 5.
- Hace popó cada hora y media, más o menos. Si se queda sucia más de una hora, se puede enfermar.
- Duerme de 11 pm a 7 am. Dormida recupera energía rápido: de 0 a 100 en unos 25 minutos (con "Dormir" del menú también).
- **Si llevas 15 minutos sin tocar la PC, se echa una siesta:** casi no gasta, no baja de 15 y no se enferma. Al volver, se despierta. Solo te pide atención cuando estás.
- Con la PC apagada tampoco sufre: el tiempo pasa más lento y nunca llega a estar en peligro.
- Se esconde sola cuando un juego o video está en pantalla completa.

### Juega contigo

- **Cárgala:** aprieta sobre ella y mueve el mouse. Cuelga del pellejo y te sigue. Al soltarla cae; si fue desde alto, se aplasta, levanta polvo y se asusta.
- **Mimos:** pásale el mouse por encima y le salen corazones.
- **Te mira:** voltea hacia el cursor cuando anda cerca.
- **Cuando se aburre** camina, se sienta, bosteza y se estira (si está cansada), baila con notas (si está feliz) o persigue una mariposa (de día).
- **Comer** le pone su plato, que se vacía; **Golosina**, una galleta; **Jugar**, una pelota que rebota y que ella atrapa.
- **Dormida** le salen Zzz, y de noche hay luciérnagas.
- **Al volver a la PC** después de su siesta, te saluda ("¡Volviste! Qué gusto").
- **Frases de ánimo:** más o menos cada 20 minutos que estás en la PC te dice algo en su burbuja ("¡Ánimo!", "¡Lo haces muy bien!", "Enfócate, tú puedes", "Todo pasa", "¡Eres el mejor!" y unas veinte más), saluda con la mano y le sale un corazón. No repite hasta decirlas todas. Algunas van con la hora (buenos días, no te desveles). Si llevas 90 minutos seguidos en la PC, te pide estirarte y tomar agua.
- Estornuda cuando está enferma (con termómetro o mareo verde) y hace berrinche cuando está triste.
- **Limpiar** la pone a barrer con burbujas; **Curar** le da su pastilla; **Dormir** saca la luna y **Despertar**, el reloj.
- Ganar una batalla trae confeti y trofeo; subir de nivel, la flecha; evolucionar, el orbe brillante (y medalla al llegar a Definitivo).

![Animaciones de reposo: sentada, bailando, con galleta, con la pelota, huevo girando, dormida, barriendo y una frase de ánimo](docs/capturas/reposo.png)

### Evolución

Solo ocurre cuando está a la vista y tú estás en la PC, para que veas la animación.

| De | A | Requisito |
|---|---|---|
| Huevo | Bebé | 1 minuto |
| Bebé | Niño | 1 hora |
| Niño | Adulto | 12 horas. **Rama buena** si en esas 12 h tuvo 3 errores o menos; si no, **rama oscura** |
| Adulto | Perfecto | 48 horas + 10 victorias |
| Perfecto (rama buena) | **Definitivo** | 72 horas + 25 victorias |

Cuenta como error dejar que el hambre o el ánimo lleguen a 0, o que pase 2 horas enferma sin curarla.

**Las 4 líneas:**

| Línea | Bebé → Niño | Rama buena | Rama oscura | Definitivo |
|---|---|---|---|---|
| Brasa (Fuego) | Pixi → Brasito | Dracoryx → Aurodrake | Grumbo → Espectro | Solarion |
| Marea (Agua) | Gotín → Aletín | Corálix → Abisaurio | Lodazal → Neblina | Marenova |
| Bosque (Planta) | Brotín → Hojito | Silvacorn → Arbóreo | Espinoso → Marchito | Gaialith |
| Tormenta | Chispi → Voltín | Truenox → Tempestad | Estático → Vacío | Zenitron |

### Carrera

Minijuego tipo "el dinosaurio sin internet", con tu mascota. Se abre con **Carrera** en su menú.

![Tres momentos de la carrera con Aletín: un pájaro, un salto sobre una roca y un pino](docs/capturas/carrera.png)

- **Espacio, ↑ o clic** para saltar; **↓** para agacharse (en el aire, baja más rápido). **Esc** para salir. La ventana se arrastra del título.
- Brinca pinos, arbustos, rocas y troncos. Desde los 300 puntos salen pájaros: el bajito se brinca, el de en medio se esquiva agachándose y el alto se deja pasar.
- Cada vez va más rápido. El récord se guarda en `ajustes.txt`.
- De día el cielo es azul; de 8 pm a 7 am, de noche con estrellas.
- Al salir le sube el ánimo y le gasta energía según cuánto corrió. Necesita estar despierta, sana y con 10 de energía.
- Desde el adulto, todas tienen hoja `_correr` con su animación de carrera; los bebés y niños usan sus cuadros de caminar, brincar y agacharse.

**Carreras solas.** A ratos (una o dos veces por hora) se pone a correr por su cuenta. Después de cada carrera o pelea descansa al menos 15 minutos antes de empezar otra sola. Hay dos, y sale una al azar:

- **En el muelle** (la barra de tareas): primero corre a su lugar, a la izquierda (al 30 % de la pantalla), y ahí corre mirando a la derecha. Del lado derecho le aparecen de 5 a 10 obstáculos (pinos, arbustos, rocas, troncos; sin pájaros) que se deslizan hacia ella, y ella sola calcula el brinco: normal, alto o, para el pino grande, **volando** si su especie vuela. De vez en cuando se tropieza con uno.
- **En las nubes** (todas desde el adulto, cada una a su manera: alas, olas, nubes, hojas o chispas): despega y vuela en diagonal hasta la franja de arriba de la pantalla, a la izquierda. Por el borde derecho entran pájaros, rocas, bolas de fuego, nubes de tormenta y bolas eléctricas, y ella los esquiva cambiando entre 3 carriles. Al final baja al muelle.
- Nunca se cruza con las peleas: no empieza si hay una pelea, y una salvaje no llega mientras corre. Si pides un **Duelo**, deja de correr primero.
- Se detiene con **clic derecho sobre tu mascota** (y entonces no corre ni pelea sola durante una hora), si la cargas, si abres su menú (si iba en el aire, cae) o con un juego a pantalla completa.
- Todo crece con el tamaño: en Gigante los obstáculos, los brincos y la velocidad son proporcionales.
- Se apagan en **Ajustes** ("Carreras solas"); si una va en curso, también se detiene.

### Vuelo

Minijuego de aletear entre columnas, en su propia ventana como la Carrera. Se abre con **Vuelo** en su menú.

![Seis momentos del Vuelo: una nube de tormenta lanza su rayo, una ráfaga de viento con rayitas blancas, el aviso ¡NUEVO RÉCORD! junto a una galleta de +5, las estrellitas de mareo tras un choque, Abisaurio en la playa y Tempestad entre nubarrones](docs/capturas/vuelo.png)

- **Espacio, ↑ o clic** para aletear; **Esc** para salir. Si chocas, **Espacio** para otra. La ventana se arrastra del título.
- Pasa por el hueco entre las columnas de roca: cada columna da 1 punto, y la galleta que sale en algunos huecos da 5. El hueco se cierra poco a poco y todo va un poco más rápido.
- **Se complica poco a poco.** Desde la columna 8 hay columnas que suben y bajan; desde la 14, ráfagas de viento (las rayitas blancas) que te empujan hacia arriba o hacia abajo; y desde la 20, a veces, una nube de tormenta. Por encima de la nube siempre se pasa; por debajo, su rayo te tumba. Antes de caer, la nube parpadea y marca por dónde va a caer.
- Cada aleteo suelta bocanadas de aire, las galletas truenan en chispas con su +5 y, al chocar, hay destello, la ventana tiembla y le dan vueltas estrellitas. Si a media partida pasas tu récord, sale **¡NUEVO RÉCORD!** arriba.
- El escenario va con su elemento: volcán (Fuego), playa (Agua), bosque (Planta) y nubarrones con rayos (Tormenta). De 8 pm a 7 am es de noche, con estrellas.
- Desde el adulto aletea con sus cuadros de vuelo de las peleas; los bebés y niños usan sus cuadros de brinco y de ataque.
- El récord se guarda en `ajustes.txt`. Al salir le sube el ánimo y le gasta energía y hambre según cuántas columnas pasó. Necesita lo mismo que la Carrera: estar despierta, sana y con 10 de energía.

### Resortera

Sobre la barra de tareas aparece una resortera de madera junto a tu mascota, y del otro lado de la pantalla un castillo de bloques con dianas. Se abre con **Resortera** en su menú.

![Dos niveles de la Resortera, con Dracoryx junto a la resortera y los puntitos de la trayectoria: arriba, una roca sobre una torre de piedra, un barril y tres dianas; abajo, dos dianas con globo, un arco de piedra y una torre de cristal](docs/capturas/resortera.png)

- **Jala a tu Pixbeast hacia atrás y suéltala.** Mientras la jalas, unos puntitos marcan por dónde va a volar. Después del tiro regresa sola a la resortera.
- **Tira todas las dianas** para pasar de nivel. Hay 3 tiros por nivel: cada diana da 500 puntos, cada bloque roto 50 y cada tiro que sobra 1000.
- Hay bloques de **cristal** (se rompen con cualquier golpe), de **madera** (aguantan un golpe mediano) y de **piedra** (solo un golpe muy fuerte). Un golpe que no alcanza a romper deja el bloque agrietado. Lo que se queda sin apoyo se cae, y una diana que cae de alto también cuenta.
- También hay **barriles** que revientan y tumban lo que tienen cerca (a veces en cadena), **rocas redondas** que ruedan y derriban lo que encuentran, y **dianas con globo** que suben y bajan en el aire: cualquier roce las tumba.
- Cada golpe se nota: astillas del material, confeti y **+500** en cada diana, explosión y humo en el barril, polvo al caer y, con los golpes fuertes, la escena tiembla y tu mascota se queda mareada con estrellitas.
- 18 niveles hechos a mano y después niveles al azar, cada vez más grandes y también con barriles, rocas y globos.
- Si se te acaban los tiros, **Otra vez** repite el nivel con los puntos que llevabas al empezarlo.
- Sale del lado donde está tu mascota: si está en la mitad derecha de la pantalla, todo va al revés.
- Todo crece con el tamaño de tu mascota, igual que las carreras solas.
- **Esc**, **clic derecho** sobre cualquier parte del juego o **Salir** en el marcador lo terminan. También termina si escondes a tu mascota, le cambias el tamaño o abres un juego a pantalla completa.
- Al terminar le sube el ánimo y le gasta energía y hambre según cuántos tiros hizo. El récord se guarda en `ajustes.txt`. Necesita lo mismo que la Carrera, y no se cruza con las peleas ni con las carreras solas.

![Los efectos de la Resortera: astillas de madera y de cristal con su +50, confeti y +500 de una diana, la explosión de un barril, un globo que revienta y tu mascota mareada con estrellitas](docs/capturas/resortera_efectos.png)

<img src="docs/capturas/resortera_marcador.png" alt="El marcador de la resortera, arriba de la pantalla: nivel, tiros, récord, puntos y el botón Salir" width="334">

### Peleas en el escritorio

Más o menos una vez por hora (de día y si estás en la PC) llega volando una criatura salvaje. Si tu mascota tiene hojas de pelea (todas desde el adulto: las 20 formas adultas, perfectas y definitivas), sale a pelear ella; si no, miras cómo pelean dos salvajes. También puedes llamarla con **Duelo aéreo**.

![Animación de una pelea en el escritorio entre Solarion y Dracoryx](docs/capturas/pelea.gif)

- Vuelan por toda la pantalla: se lanzan bolas de su elemento, rocas, troncos, cocos y bombas; se atrapan y se regresan los proyectiles, o los batean con la cola.
- Combos de puños, patadas y coletazos, agarres (la hélice, el azotón, la llave al cuello, el abrazo de oso), choques de forcejeo, objetos pesados (rocas, troncos, árboles, cristales), especiales elementales y patadas rebotando en las orillas de la pantalla.
- **El daño se ve:** números de daño, barra de vida, escamas y cuernos que saltan, y cada vez más golpeados (raspones, chichones, ala rota, humo). Cuando les queda poco, tienen un "¡Aún no!" que les devuelve algo de vida, una sola vez.
- Al final el perdedor queda noqueado con estrellitas, el ganador festeja y se dan la mano. La salvaje se va volando.
- Si pelea la tuya, cuenta como batalla: ganar da XP y victoria; perder baja ánimo y energía. La ventaja elemental también cuenta.
- **Haz clic en la salvaje** para darle un zape (o en cualquiera, si solo miras).
- **Clic derecho sobre cualquier luchador** termina la pelea al momento, sin ganador ni perdedor. Apagar "Peleas al azar" en **Ajustes** también termina la que esté en curso.
- Un juego o video a pantalla completa corta la pelea al instante.

### Batallas por turnos y ataques

**Batalla** en su menú abre una pelea por turnos en la arena de su elemento.

![Batalla por turnos: Corálix contra un Aletín salvaje en la arena de agua](docs/capturas/batalla.png)

Hay 16 ataques, 4 por elemento:

| Fila | Fuego | Agua | Planta | Tormenta | Poder | Energía | Acierto |
|---|---|---|---|---|---|---|---|
| 1 | Ascua | Chorro | Espora | Chispazo | 1× | 0 | 100 % |
| 2 | Aliento ígneo | Remolino | Hojas filo | Anillo eléctrico | 1.4× | 8 | 95 % |
| 3 | Rayo solar | Bomba de lodo | Látigo espina | Relámpago | 1.8× | 15 | 85 % |
| 4 | Tajo de luz | Maremoto | Raíz furiosa | Agujero negro | 2.3× | 25 | 75 % |

- **Desbloqueo:** cada forma que consigues desbloquea el ataque básico de su elemento y su ataque especial. La ventana de Ataques te dice qué forma desbloquea cada uno.
- **Set:** hasta 4 ataques, de cualquier elemento que tengas desbloqueado. Si no armas ninguno, usa los dos de su forma actual.
- **Afinidad:** los ataques de su propio elemento pegan **1.2×**.
- **Ventaja elemental:** cuenta el elemento del **ataque**: Fuego > Planta > Tormenta > Agua > Fuego. Con ventaja pegas 1.4×; en contra, 0.75×.
- **Huir** funciona el 70 % de las veces. **Esc** siempre sale (cuenta como huir). Ganar da XP, sube de nivel y suma victorias para evolucionar.

![Editor de ataques de Brasito: el set de 4 y los ataques desbloqueados por elemento](docs/capturas/ataques.png)

### Colección: equipo, reserva y álbum

![Ventana Colección: el equipo en reserva y el álbum con las formas por descubrir en silueta](docs/capturas/coleccion.png)

- **Equipo:** la mascota en pantalla, más hasta **8 en la reserva**. En la reserva no les da hambre ni envejecen: su edad y su reloj de evolución se pausan.
- **Sacar** una de la reserva manda a la reserva la que tienes ahora.
- **Huevo nuevo** (eliges entre 3): la actual se va a la reserva. Así puedes criar una de cada elemento.
- **Liberar** pide un segundo clic para confirmar. No se borra: el archivo queda en `reserva\liberadas\`, por si te arrepientes.
- **Álbum:** las 32 formas. Las que no has tenido se ven como silueta. Es de todo el equipo: cualquier mascota que llegue a una forma la suma.

### Dónde se guarda tu partida

Todo queda en la carpeta de Pixbeast:

| Archivo | Qué es |
|---|---|
| `mascota.txt` | La mascota en pantalla, con el álbum y su set. Se guarda cada minuto |
| `mascota.txt.bak` y `.bak2` | Copias de la partida cada 6 horas (la de ahora y la anterior). Si `mascota.txt` falta o se daña, se usa la copia buena más reciente; si todas están dañadas, se apartan como `.dañado` antes de empezar con un huevo nuevo |
| `reserva\` | Las mascotas en reserva, un archivo por mascota. `reserva\liberadas\` guarda las liberadas |
| `ajustes.txt` | Peleas al azar, frases, carreras solas, tamaño, transparencia y los récords de la carrera, el vuelo y la resortera |
| `log.txt` | Arranques, intercambios, huevos y errores (nunca pasa de 64 KB) |

Si borras la carpeta, se pierde la partida: **`Pixbeast.exe` no la trae**, es solo el programa. Si la carpeta no deja escribir (por ejemplo, dentro de `Archivos de programa`), tu mascota te avisa con "¡No puedo guardar mi partida!": muévela a una carpeta tuya, como `Documentos\Pixbeast`.

### Respaldar antes de formatear o cambiar de PC

Con el instalador, la carpeta es `%LOCALAPPDATA%\Pixbeast` y se borra al formatear. Antes:

1. Clic en el ícono de Pixbeast junto al reloj > **Ajustes...** > **Respaldar mi mascota...**
2. Guarda el archivo `Pixbeast-respaldo-....zip` en una USB o en la nube. Si lo dejas en el disco de Windows, te avisa que lo copies a otro lado.

En la PC nueva (o ya formateada): instala Pixbeast, abre **Ajustes...** > **Recuperar un respaldo...**, elige ese archivo y confirma. Pixbeast se cierra y se vuelve a abrir con tu mascota, tu equipo y tus récords. La partida que tenía (por ejemplo, el huevo nuevo) no se borra: queda en `antes_de_recuperar\`.

Con una versión anterior a la 4.22, o si Pixbeast no abre, se hace a mano: apaga Pixbeast y copia `mascota.txt` (con sus `.bak`), la carpeta `reserva` y `ajustes.txt`. En la 4.22 o más nueva, **Recuperar un respaldo...** también acepta el `mascota.txt` de esa carpeta copiada.

### Problemas conocidos

- Si cambias la escala de pantalla de Windows (100 %, 125 %…), se verá más grande o más chica hasta que cierres sesión o reinicies la PC.
- Al abrir una batalla, la RAM sube por un momento (unos 20 MB) y luego baja sola.

### Actualizaciones seguras

La actualización automática viene **apagada**; la enciendes tú en Ajustes. Cuando está encendida:

- Solo le pregunta a `api.github.com` por este repositorio (`amper217/Pixbeast`) y solo descarga de su página de Releases.
- Cada Release trae, junto al zip, un archivo `.zip.sig`: la **firma digital** del zip, hecha con una llave privada que solo tiene el autor en su computadora. Pixbeast lleva dentro la llave pública correspondiente y **revisa la firma antes de abrir el zip**.
- Si la firma no coincide (el zip se cambió, lo firmó otra llave o no trae firma), **no instala nada** y lo anota en `log.txt`.

Así, aunque alguien proponga cambios al código o incluso entrara a la cuenta de GitHub, no podría hacer que tu Pixbeast instale algo que el autor no firmó. Los cambios de otras personas solo llegan al código si el autor los revisa y los acepta.

## Compilar desde el código

Todo el programa está en un solo archivo, `Mascota.cs` (C# con WPF, .NET Framework 4.x). Se compila con el `csc.exe` que ya trae Windows: no necesitas Visual Studio.

**Necesitas:** Windows de 64 bits con .NET Framework 4.x. Para regenerar los sprites desde `arte\`, además Python 3 con Pillow (`pip install pillow`), disponible como `python`.

1. Compila. Genera `Pixbeast_nueva.exe` (sin tocar la Pixbeast que esté corriendo) y las vistas previas del menú, la batalla, los huevos, la colección y los ataques en `vista\`:
   ```powershell
   powershell -ExecutionPolicy Bypass -File .\compilar.ps1
   ```
   - `-Sprites`: antes regenera `sprites\` desde `arte\` con `preparar_arte.py`.
   - `-Prueba`: además pelea una batalla automática y muestra el pico de RAM.
2. Instálala. Reemplaza `Pixbeast.exe` por la nueva, guarda la anterior como `Pixbeast_anterior.exe`, la pone en el inicio de Windows y en el menú Inicio, y la abre:
   ```powershell
   powershell -ExecutionPolicy Bypass -File .\instalar_mascota.ps1
   ```
3. Para armar el zip de un Release: `powershell -ExecutionPolicy Bypass -File .\empaquetar.ps1`. Deja `dist\Pixbeast-<versión>.zip` con lo necesario para jugar (sin partidas, arte ni código).

**Otro ícono para el `.exe`:** `python hacer_icono.py marea_3_coralix` (o cualquier especie; por defecto, Brasito), y luego compila.

### Pruebas sin ventanas

Córrelas siempre en una **carpeta aparte y vacía**: copia ahí `Pixbeast_nueva.exe`, `sprites\` y `mascota.ico`. Así crean su propia partida y no tocan la tuya. Dejan sus resultados en esa carpeta, y el programa sale con **código 1** si alguna comprobación falla (0 si todo salió bien), así que sirven para automatizar. `--prueba-equipo` y `--prueba-datos` se niegan a correr en una carpeta que ya tiene partida.

| Comando | Qué prueba | Qué deja |
|---|---|---|
| `Pixbeast_nueva.exe --prueba-equipo` | Reserva, huevos nuevos, liberar y el ícono de la bandeja | `prueba_equipo.txt` |
| `Pixbeast_nueva.exe --prueba-datos` | Partidas dañadas o incompletas y sus respaldos, respaldar y recuperar con `.zip` (un zip con nombres raros no escribe fuera de la carpeta), intercambio con fallo al guardar, cerrar una batalla o una carrera a medias, cambiar el tamaño en plena pelea e interrumpir un vuelo | `prueba_datos.txt` |
| `Pixbeast_nueva.exe --prueba-pelea marea_3_coralix` | Una pelea completa en el escritorio (a media pelea suelta las imágenes guardadas y debe seguir igual) y el ícono de la bandeja | `vista_pelea.png` (fotos de la coreografía), `vista_bandeja.png`, `vista_icono_bandeja.png` y `prueba_pelea.txt` |
| `Pixbeast_nueva.exe --prueba-carrera marea_2_aletin` | La carrera con piloto automático (y que sin piloto choque) | `vista_carrera.png` y `prueba_carrera.txt` |
| `Pixbeast_nueva.exe --prueba-vuelo` | El vuelo con piloto automático (50 columnas, con columnas que se mueven, viento y nubes con rayo), que sin piloto choque, que el rayo tumbe, el aviso de récord a media partida, los efectos, el récord, el premio y los escenarios de 5 especies | `vista_vuelo.png` y `prueba_vuelo.txt` |
| `Pixbeast_nueva.exe --prueba-resortera` | Que los castillos de los niveles 1 a 40 se queden quietos y quepan, que un apuntado automático gane los 18 niveles, 432 tiros variados sin piezas encimadas ni bajo el suelo, el barril en cadena, la roca que rueda, la diana con globo, los efectos, la partida desde los dos lados, el récord y el premio | `vista_resortera.png`, `vista_resortera_grande.png`, `vista_resortera_grande2.png`, `vista_resortera_efectos.png` y `prueba_resortera.txt` |
| `Pixbeast_nueva.exe --prueba-muelle` | Las carreras solas de 6 especies, en tierra y en el aire, en Grande y Gigante con la escala de Windows al 125 % | `vista_muelle.png` y `prueba_muelle.txt` (los choques deben ser 0) |
| `Pixbeast_nueva.exe --prueba-reposo` | Cada animación de reposo | `vista_reposo.png` y `prueba_reposo.txt` |

**Ver una pelea en tu pantalla** sin tocar tu mascota: `Pixbeast_nueva.exe --pelea-sola brasa_3_dracoryx tormenta_3_truenox` (anota el resultado y la memoria en `pelea_sola.txt`).

**Medir la memoria:** en una carpeta aparte (con `sprites\`, `mascota.ico` y una copia de `mascota.txt`), `Pixbeast_nueva.exe --medir 120` corre una copia casi invisible durante 120 s sin chocar con la tuya, y se cierra sola; mide su memoria desde fuera (Administrador de tareas o `Get-Process`). Opciones: `tierra` o `aire` (corre una carrera tras otra), `tamanos` (cambia de tamaño cada 5 s y anota cómo queda la ventana), `resortera` o `vuelo` (juega sola, una partida tras otra; las ventanas del juego van casi invisibles y no atrapan clics), `sin-recoger` (sin la limpieza frecuente de basura, para comparar) y `sin-bandeja`.

### Herramientas

En `herramientas\` (cada una explica su uso en las primeras líneas):

- `medir.ps1`: corre varias copias con `--medir` y compara su memoria y CPU.
- `mosaico.py`: arma un mosaico de las 17 hojas de pelea de una especie para revisarlas de un vistazo.
- `vigilar_tamano.ps1`: observa la ventana de la Pixbeast que está corriendo mientras cambias el tamaño.

### Cómo se mantiene baja la memoria

Recoge la basura reciente de .NET cada ~2 s (si no, .NET la deja crecer y la memoria visible se duplica), no crea textos nuevos en cada cuadro de animación, suelta las hojas de sprites que ya no usa al terminar peleas y carreras (y, a media pelea, los cuadros que llevan 8 s sin usarse), el ícono de la bandeja usa la llamada directa de Windows (sin cargar WinForms), dibuja sin GPU, mueve sus ventanas en un solo paso y cada 5 minutos devuelve a Windows las páginas que no usa. Así usa de 5 a 9 MB en reposo según el Administrador de tareas; unos 8–10 MB mientras corre o vuela sola y en el Vuelo, unos 17 MB en la Resortera y de 25 a 40 MB en una pelea en el escritorio, aunque dure varios minutos.

## Crear criaturas

¿Quieres rehacer una criatura o agregar una nueva? La guía [Cómo crear criaturas para Pixbeast](prompts_codex.md) explica el formato de las hojas de sprites, el flujo completo (generar la imagen, guardarla en `arte\`, compilar con `-Sprites`, armar la versión HD) y trae los prompts de cada hoja. También está en PDF: [Guia_crear_criaturas_Pixbeast.pdf](docs/Guia_crear_criaturas_Pixbeast.pdf).

**Hojas opcionales por especie:** `<especie>_reposo.png` (sentada, bostezo, estirarse, baile ×2, colgando, aplastada) y `<especie>_acciones.png` (comer ×2, agazaparse, salto, estornudo, saludo, enojo, susto). Si una falta, esa especie usa sus cuadros normales. Una especie entra a las peleas en el escritorio en cuanto tiene sus hojas `_vuelo`, `_punos`, `_recibir`, `_combate` y `_danio`.

## Archivos

| Archivo | Qué es |
|---|---|
| `Mascota.cs` | Todo el código: un solo archivo de C# (WPF, .NET Framework) |
| `compilar.ps1` | Compila a `Pixbeast_nueva.exe` sin tocar la que está corriendo |
| `instalar_mascota.ps1` | Instala la recién compilada, la pone en el inicio de Windows y en el menú Inicio, y la abre |
| `desinstalar_mascota.ps1` | La quita del inicio y del menú Inicio (no borra nada más) |

Los dos scripts cierran solo la Pixbeast que corre desde su propia carpeta: primero le piden cerrarse (así guarda la partida) y solo la cierran a la fuerza si no responde. El instalador se detiene ante cualquier error y, si la sustitución del `.exe` falla, regresa la versión anterior.
| `herramientas\firmar_release.ps1` | Crea la llave de firma (una sola vez) y firma el zip de cada Release. `empaquetar.ps1` lo llama solo si encuentra la llave |
| `empaquetar.ps1` | Arma en `dist\` el zip del Release, su firma y el instalador `Pixbeast-Setup.exe` |
| `Instalador.cs` | El código del instalador de un clic (lo compila `empaquetar.ps1`) |
| `preparar_arte.py` | Convierte las hojas de `arte\` en `sprites\` |
| `hacer_icono.py` | Crea `mascota.ico` a partir de un sprite (por defecto Brasito) |
| `mascota.ico` | El ícono del `.exe` |
| `arte\` | Las hojas originales (1024 px) de cada criatura, efecto y arena |
| `arte\registros\` | Los prompts y las revisiones de cada hoja generada (Pixbeast no los lee) |
| `sprites\` | Los sprites a tamaño real (32×32 por cuadro) que usa el programa |
| `sprites_hd\` | Las criaturas con el doble de detalle (64×64 por cuadro) para el estilo HD. Las arma `herramientas\preparar_hd.py` a partir de las imágenes originales de Codex |
| `prompts_codex.md` | La guía para crear criaturas, con los prompts de cada hoja |
| `herramientas\` | Scripts para medir la memoria y revisar las hojas de pelea |
| `docs\capturas\` | Las imágenes de este README |
| `docs\LEEME_paquete.txt` | La plantilla del `LEEME.txt` que va en el zip |
| `docs\notas-version-4.11.md`, `docs\notas-version-4.12.md` | Las notas de cada versión |
| `LICENSE` / `LICENSE-ARTE.md` | Las licencias del código y del arte |

Al compilar y jugar se crean también `Pixbeast_nueva.exe`, `vista\`, `dist\` y los archivos de tu partida. Ninguno se guarda en git.

## Licencia y créditos

- **Código** (`Mascota.cs`, scripts `.ps1` y `.py`): [MIT](LICENSE).
- **Arte** (`arte\`, `sprites\`, `sprites_hd\` y `mascota.ico`): [CC BY 4.0](LICENSE-ARTE.md). Puedes usarlo y modificarlo dando crédito.

Pixbeast es un proyecto de **amper217**. Las criaturas son diseños originales del proyecto; las imágenes se generaron con el generador de imágenes de ChatGPT/Codex (OpenAI) a partir de los prompts originales que vienen en [prompts_codex.md](prompts_codex.md) y en `arte\registros\`.
