# Zombie Survival

Supervivencia en 3D y horizontal, con la cámara detrás del personaje o a través de sus ojos. Funciona sin conexión. Todas las cifras son provisionales salvo que entre hordas pasa un minuto como máximo.

## Controles

| Acción | En el teléfono | En el ordenador |
| --- | --- | --- |
| Moverse | Joystick izquierdo | WASD o flechas |
| Mirar | Arrastrar por el lado derecho | Arrastrar con el botón derecho |
| Atacar | Botón grande; se puede mantener | Espacio |
| Esquivar | Botón de esquivar; gasta 25 de energía. Corriendo, se desliza | C |
| Saltar | Botón de saltar, encima del de esquivar; gasta 12 de energía. Junto a algo bajo, pasa por encima | X |
| Soltar la furia | Botón de la llama, cuando se llena | F |
| Recoger, talar, registrar, reparar, abrir | Botón amarillo, cuando aparece | E |
| Correr | Mantener el botón de correr | Mayús |
| Cambiar de vista | Botón junto al mapa | V |
| Mochila | Botón de la mochila | I |
| Construir y girar | Botones Construir y girar | B y R |
| Pausa o volver | Botón de pausa o gesto de volver | Escape |

## El campo y la ciudad

- **El campo** mide 180 metros de lado, más del doble de superficie que antes, y no es plano: 24 colinas y hondonadas, terrazas y una cantera. Tiene 26 lugares con nombre: los 17 de siempre (cabaña, granero, granja, molino, pozo, capilla, cementerio, tienda de carretera, autobús, torre de vigilancia, casa del árbol, caravana, invernadero, ruinas, mina, muelle y torre de agua) y el puesto de control, el aserradero, la cantera, el laboratorio, el campamento perdido, la antena y Valle Claro, con su casa comunal, su enfermería y su taller.
- **La ciudad** mide 144 metros de lado: 16 manzanas con calles, coches parados, edificios cerrados y nueve lugares donde entrar o buscar. Solo sale en la historia.
- Cada lugar se puede registrar una vez por ronda. Según el sitio da comida, chatarra, fibra, madera, piedra o flechas. El granero, la torre de vigilancia y la mina guardan además un hacha, un arco y un pico la primera vez.
- Los árboles, la hierba y los arbustos se mecen con el viento. Hay ciervos, zorros, conejos, cuervos y búhos, que huyen si te acercas.
- El bosque está muerto en gran parte: árboles retorcidos con ramas como garras, zarzas, colores marchitos, niebla baja que se arrastra por el suelo y bordes oscuros. De día solo hay una luz gris; el atardecer es rojo sangre y de noche sale una luna enorme.
- **El Acechador**, una figura muy alta con cráneo de ciervo, mira desde entre los árboles. Nunca se acerca ni hace daño: se deshace si caminas hacia él, si lo miras demasiado o si apartas la vista. No aparece con zombis cerca.
- Junto a los senderos hay señales: figuras de palos colgadas, estacas con cráneos, tumbas solas, círculos de velas y un columpio que se mueve sin nadie y se para cuando te acercas. Los espantapájaros solo se giran cuando no los miras.
- A veces unos pasos suenan detrás de los tuyos y dan uno más cuando te paras. También se oyen aullidos lejanos, golpes en una puerta, una caja de música cerca de las casas y cuervos.
- De noche algunos faroles fallan y hay ojos entre los árboles que se apagan si te acercas. Nueve segundos antes de la horda el bosque se queda en silencio. Con poca vida se oyen latidos.
- Todo esto solo asusta: no cambia la dificultad ni lo que se recoge, no hay sangre, y con «Movimiento reducido» nada parpadea ni se balancea.
- **Un día entero dura 20 minutos** (`ForestDay`, con pruebas) y nada lo acelera ni lo frena: ni las hordas, ni llamarlas antes de tiempo. Amanecer rosado, mañana gris, un mediodía en que asoma el sol, tarde dorada, atardecer rojo, hora azul y noche cerrada. El sol y la luna cruzan el cielo despacio y las sombras giran con ellos. El propietario lo pidió el 28 de diciembre de 2026: antes pasaba un día entero en cada horda y se veía raro.
- La partida empieza a media tarde. La primera horda llega con el cielo rojo, y de ahí se entra en la noche. Las siguientes llegan **de día o de noche**, según la hora que sea.
- Cada horda trae su propia niebla oscura a cualquier hora, así que también da miedo de día. Al caer el último zombi se levanta.
- Al amanecer cantan los únicos pájaros del bosque.
- Arriba en el centro, una ventana redonda enseña el sol o la luna por donde van, con el número del día y la parte del día escritos.
- El mapa pequeño, de marco cuadrado, muestra senderos o calles, lugares descubiertos, objetivos y zombis. **Al tocarlo se abre a pantalla completa** y el tiempo se para; en el ordenador, con la tecla M.

### Dos maneras de verlo

Un botón junto al mapa cambia entre **desde atrás** y **primera persona**, cuando se quiera y sin parar la partida. También está en la pausa y en la tecla V. Se recuerda para la próxima vez. En el primer amanecer se avisa una sola vez de que existe; quien ya lo haya tocado no recibe el aviso.

- En primera persona se ven las manos con la chaqueta que lleve el superviviente y el arma que tenga. Cada arma tiene su forma de sostenerla, sus golpes y su trabajo: talar, picar, cortar, construir, comer.
- **El daño, el alcance y el ángulo de los golpes son los mismos en las dos vistas** (`FirstPerson`, con pruebas): nadie juega con ventaja por elegir una.
- Una marca pequeña en el centro cambia de forma: un punto, un círculo si hay algo que recoger y cuatro rayas si un golpe llegaría.
- Desde dentro nadie se ve la espalda, así que el aviso de quien viene por detrás crece al acercarse, y otro dice de qué lado vino cada golpe.
- Para construir, la pieza va donde se mira en el suelo.
- La caída y el momento de levantarse se ven desde fuera.
- Con «Movimiento reducido» la vista cambia de golpe y la cámara no sube y baja con los pasos ni rueda en las esquivas.
- Los destellos al golpear son mucho más suaves, porque de cerca un zombi ocupa media pantalla.

### Realismo que no frena el teléfono

De una lista de técnicas usadas en juegos de consola, estas son las que lleva el bosque y las que no. Las caras solo se encienden en los teléfonos que pueden, y se apagan solas si la partida va lenta. La lista entera, con los tres niveles de imagen, está en [IMAGEN.md](IMAGEN.md).

| Técnica | En el bosque |
| --- | --- |
| Ruido por fórmula | Sí: nubes, mares de la luna y niebla que se mueve |
| Relieve en las superficies | Sí. El suelo siempre; las rocas, la madera, el metal y la ropa, desde la imagen media |
| Superficies mates y brillantes | Sí: la tierra húmeda brilla hacia la luna cuando hay niebla; la hierba, nunca. Desde la imagen media, cada material tiene su brillo |
| Sombra en los rincones | Sí, calculada una vez en Blender y guardada en cada modelo |
| Luz que rebota | Aproximada: tres colores de luz ambiente que cambian con la hora |
| Niebla con volumen | Sí: se apoya en el suelo, se mueve con el viento y se tiñe hacia el sol |
| Destello al disparar | Sí, en rayos y explosiones: iluminan el suelo y los árboles un instante. Como mucho dos por segundo, y ninguno con movimiento reducido |
| Marcas de impacto | Sí: una mancha oscura que se queda 45 segundos donde algo estalló o cayó |
| Objetos que se rompen | Sí: el refugio se astilla al caer y los zombis se desarman |
| Partículas y estelas | Sí, en un solo dibujo para todas |
| Retroceso y temblor | Sí, y se quita con movimiento reducido |
| Final de cine (ACES) | Una versión corta: lo muy brillante se cierra poco a poco en vez de quemarse |
| Resplandor | Un halo suave en faroles y ojos. El de verdad, en la imagen completa |
| Reflejos en el agua | El lago toma el color del cielo y el brillo del sol. En la imagen completa refleja además el bosque, y solo si se está cerca, porque lo dibuja otra vez en pequeño |
| Sombras de borde suave | Solo en la imagen completa: cuatro lecturas más por punto de la pantalla |
| Desenfoque de fondo | No: estorba para ver lo que se acerca |
| Desenfoque de movimiento | No: marea en una pantalla pequeña |

Las fórmulas se leen con un compilador (`tools/shaders/check.py`), que no sustituye a abrirlas en Unity.

## La historia

El propietario la pidió el 29 de diciembre de 2026: empezar de la nada en la ciudad, huir de refugios que ya no lo son, llegar al campo, a una comunidad, rescatar gente y buscar la cura. Al tocar **Jugar** se elige entre la historia y **Sin fin**, la partida de siempre.

| Capítulo | Dónde | Qué pasa |
| --- | --- | --- |
| 1. La ciudad apagada | Ciudad, atardecer | Sin nada en las manos: buscar un arma en casa, oír la radio, conseguir comida en el supermercado y llegar al refugio San Martín |
| 2. El refugio | Ciudad, noche | El refugio está infectado. Nora, encerrada dentro, sabe arreglar un bus: batería, combustible, una horda y a la carretera |
| 3. El campo | Campo, mañana | El campamento de la hoguera: madera, tres piezas de refugio, dos hordas y una señal de radio en la antena |
| 4. Valle Claro | Campo, mañana | Una comunidad que pide ayuda: rescatar a Bruno, Tomás y Lía, en el orden que se quiera, y defender la casa comunal |
| 5. Volver a la ciudad | Ciudad, noche | De vuelta por la Dra. Salas y las medicinas del hospital |
| 6. La cura | Campo, tarde | Tres muestras de los zombis más raros, un generador, una horda y el Coloso |

- Cada capítulo tiene varios puntos guardados. Quien cae vuelve al último con lo que llevaba, y **el siguiente intento es un poco más amable**: comida en la mochila, armas reparadas y hasta un 45 % menos de daño si cae varias veces en el mismo sitio (`StoryFalls`, con pruebas). El juego lo dice. Se olvida al llegar a un punto nuevo.
- En la historia hay zombis tranquilos que caminan sin rumbo. Ven a quien tienen delante, y oyen a quien corre aunque haya una pared: se puede pasar despacio por detrás (`Calm`, con pruebas).
- Las conversaciones paran el tiempo, se pueden saltar, y ninguna horda empieza mientras alguien tiene algo que decir.
- Un capítulo superado se puede repetir sin perder lo avanzado. La historia no da puntos para los récords: solo cuenta los zombis.
- Todo está escrito en `Core/Story`, sin Unity. Las pruebas comprueban que cada capítulo se puede terminar y que nada de lo que pide falta en el mapa.

### Las personas y las casas

Después del capítulo 4 (la doctora, después del 5), las seis personas viven en el campo también en la partida sin fin. Se habla con ellas con el botón amarillo, y **nada de esto cuesta dinero**:

| Quién o qué | Qué hace |
| --- | --- |
| Nora, taller | Repara el arma que se lleva en la mano por 3 de chatarra |
| Bruno, cocina | 3 raciones por horda |
| Tomás, huerta | 8 de madera por horda |
| Lía, puesto | 10 flechas por 4 de piedra |
| Dra. Salas, enfermería | Cura todas las heridas, una vez por horda |
| Marta, casa comunal | Conversa |
| Camas, cocinas, botiquines, sierra y bancos de las casas | Descansar, cocinar, curarse, sacar tablas y fabricar |

En diez edificios se puede entrar: tu casa, el supermercado, la farmacia, el taller, el refugio y el hospital en la ciudad; la casa comunal, la enfermería, el taller de Valle Claro y el laboratorio en el campo. El techo desaparece al pasar la puerta, para ver dentro.

## Una partida

1. Hay 45 s para reunir material antes de la primera horda, que ya trae seis zombis. «Horda ya» la adelanta.
2. La primera horda tiene 3 zombis. Hasta la undécima, casi todas traen alguno nuevo.
3. Cada cinco hordas llega el Coloso del bosque. Antes de golpear el suelo aparece un círculo rojo durante 1 s: hay que salir de él o esquivar. Los brutos dan un golpe parecido, más pequeño.
4. Al derrotar al último zombi hay un descanso de un minuto como máximo, que se acorta con las rondas hasta 36 s.
5. Al perder toda la vida tras 45 segundos o más se puede [levantar con un anuncio o un billete](MONETIZACION.md), hasta tres veces: vuelve con el 60 % de la vida, los zombis cercanos retroceden y hay 3 segundos sin daño. Si no, la partida acaba. El resumen muestra tiempo, horda, zombis, recursos, los dones aprendidos y los puntos: 10 por zombi, 100 por horda superada, 1 por segundo y los de la racha.

### Cada horda, más difícil

| Por cada horda | Cuánto sube | Hasta |
| --- | --- | --- |
| Cantidad de zombis | Siempre hay más que en la anterior | Sin límite; 25 a la vez |
| Vida | 4 %, y cada vez más deprisa: 30 % más en la horda 5, el doble en la 10 y cinco veces en la 20 | Sin límite |
| Daño | 3 %, y cada vez más deprisa: 21 % más en la horda 5 y 72 % en la 10 | 3 veces |
| Velocidad | 1,2 % | Un 20 % más |
| Tiempo entre un zombi y otro | 0,02 s menos | 0,35 s |

Ningún zombi corre más que el paso normal del superviviente, por avanzada que esté la partida; solo es más rápido el salto del corredor. Las cifras están en `RoundStrength`, en `Scripts/Core/HordeCycle.cs`, y las pruebas comprueban que cada horda supera a la anterior hasta la 200.

## La linterna y los dones

Cada zombi que cae suelta brasas que vuelan solas hasta la linterna. También hay una dentro de cada árbol, roca o coche que se agota, y tres en cada lugar que se pisa por primera vez. Al llenarse, el bosque se para y se elige **un don entre tres**. Quien ya jugó alguna partida empieza con uno.

- Se llevan seis dones como mucho, cada uno con tres niveles. La primera vez siempre hay alguno que se ve en el bosque.
- «Cambiar las tres» se puede usar una vez por partida. «No, gracias» cura 25 de vida.
- No hay reloj para elegir y nada de esto se vende: ni las brasas, ni los dones, ni los cambios.

| Don | Qué hace |
| --- | --- |
| Filo, Manos rápidas, Brazo largo | Más daño, golpes más seguidos y más alcance |
| Botas ligeras, Respiro, Aguante | Correr más, cansarse menos y más vida |
| Rayo | Cada pocos golpes cae un rayo que salta de un zombi a otro |
| Estela de fuego | Rodar deja brasas que queman |
| Luciérnagas | Giran alrededor y golpean |
| Onda | Los golpes fuertes empujan a todos |
| Escarcha | Los golpeados caminan más lento |
| Corteza, Savia, Último aliento | Devolver daño, curarse al derrotar y resistir una vez en lugar de caer |
| Amigo zorro | Un zorro pelea al lado |
| Furia larga, Buen ojo, Semillas, Imán | Más furia, más cosas por el suelo, zombis que estallan en esporas y recoger de lejos |

Algunas parejas despiertan un **don secreto**: Tormenta (Rayo 3 y Manos rápidas 2), Fuegos fatuos (Luciérnagas 3 y Estela de fuego 2), Avalancha (Onda 2 y Aguante 2) y Reacción en cadena (Semillas 2 y Filo 3). La carta avisa de con quién se junta.

Lo que se pisa se recoge solo, hasta un hueco de la mochila por cosa. Las reglas están en `Scripts/Core/Boons.cs`.

## Golpes nuevos

| Movimiento | Cómo se hace | Qué pasa |
| --- | --- | --- |
| Embestida | Atacar mientras se corre | Salta hasta 2,8 m y golpea más fuerte; gasta 20 de energía |
| Giro | Atacar justo al salir de rodar | Alcanza a todos los de alrededor |
| Esquiva perfecta | Rodar justo antes de recibir un golpe | No cansa, el tiempo se frena medio segundo y el siguiente golpe vale el doble |
| Furia | El botón de la llama, cuando se llena peleando | 6 s con más daño, más velocidad y golpes más seguidos |
| Racha | Derrotar a varios seguidos | Suma puntos y sube de palabra, de «¡Bien!» a «¡Leyenda del bosque!» |

El último zombi de cada horda cae a cámara lenta. Con «Movimiento reducido» el tiempo no se frena.

## Moverse por el bosque

Pedido por el propietario el 28 de diciembre de 2026. Las cifras están en `Scripts/Core/Leaps.cs` y las comprueban las pruebas y las sesiones `saltos` y `trepar`.

| Movimiento | Cómo se hace | Qué pasa |
| --- | --- | --- |
| Saltar | Botón de saltar | Sube 1,1 m. Mientras está en el aire no lo alcanzan las manos del arrastrado ni los golpes contra el suelo. Si se pulsa un instante antes de caer, salta al caer |
| Deslizarse | Esquivar mientras se corre | Más largo y más bajo que rodar. Tumba a quien toca y pasa entre las piernas del acorazado |
| Pasar por encima | Saltar junto a algo que no llegue al pecho | Cruza al otro lado de vallas, troncos, coches y barricadas, o se queda encima si hay sitio |
| Golpe en caída | Atacar en el aire | Cae con todo su peso y golpea a los de alrededor; gasta 14 de energía |
| Tirolesa | «Subir» en el mástil | Tres cables: de la torre de vigilancia, de la torre de agua y de la mina cerrada, siempre hacia el claro. Nadie alcanza a quien va colgado, y la barra tarda un poco en volver |

- Subirse a un coche **no es un refugio**: los zombis alcanzan a quien está encima, y de lo que es demasiado alto se resbala.
- Cada movimiento se explica una sola vez, en calma y cuando viene al caso. Dos avisos nunca salen a la vez.
- El botón de saltar está donde el pulgar llega sin soltar el de atacar.

## Los zombis

| Zombi | Aparece en la horda | Qué hace | Cómo responder |
| --- | --- | --- | --- |
| Caminante | 1 | Avanza despacio. Desde la horda 2, uno de cada cinco pierde una pierna al caer y sigue a rastras | Golpearlo hasta que no se mueva |
| Arrastrado | 2 | Le falta una pierna y se esconde en la hierba. Agarra el tobillo y frena durante 1,4 s | Esquivar suelta el agarre |
| Corredor | 3 | A cuatro patas, casi el triple de rápido que un caminante, y salta | Esperarlo y esquivar |
| Hinchado | 3 | Silba y estalla en 3 m, también al morir. Hace más daño a los otros zombis que a ti | Alejarse, o llevarlo hacia el grupo |
| Armado | 4 | Lleva una herramienta: alcanza el doble y rompe paredes | Golpear y retirarse |
| Caído | 5 | Parece muerto hasta que te acercas. Entre hordas también espera junto a las casas | Fijarse en el suelo |
| Gritón | 6 | Se queda lejos y su grito trae a dos más y enfurece al resto | Cualquier golpe lo interrumpe |
| Bruto | 6 | Aguanta mucho y golpea el suelo | Salir del círculo |
| Saltador | 7 | Se agacha, marca un círculo y cruza el claro de un salto. Si falla, queda mareado y recibe la mitad más de daño | Salir del círculo y golpearlo mareado |
| Escupidor | 8 | Se queda lejos y tira bolas de barro. El charco frena a la mitad durante 5 s | Saltar la bola, o devolverla de un golpe |
| Acorazado | 9 | Viene detrás de la puerta de un coche, que para casi todo lo que llega de frente | Rodearlo, deslizarse entre sus piernas o romper la puerta con golpes fuertes |
| Excavador | 10 | Viene bajo tierra, también por debajo de las paredes. Se ve moverse el suelo | Alejarse de donde el suelo se mueve y golpear cuando sale |
| Sombra | 11 | Solo se le ven los ojos. La luz de la linterna o de la hoguera la descubre y la frena | Quedarse cerca de la luz |
| Coloso | Cada cinco | El jefe | Salir del círculo rojo |

La primera vez que aparece cada uno, un aviso explica cómo responder.

Los cinco últimos son del 28 de diciembre de 2026. Desde la horda 7 llega uno nuevo en cada una y, desde la 12, se turnan de tres en tres, para que ninguna horda sea igual a la anterior. Todos avisan en el suelo antes de golpear y a todos se les puede dejar atrás andando. Sus reglas están en `Scripts/Core/ZombieTricks.cs` y la sesión `nuevos` los pone a prueba.

### Zombis que se desarman

| Zombi | Cuándo pierde un brazo |
| --- | --- |
| Caminante | 40 % de los golpes fuertes |
| Bruto | 75 % de los golpes fuertes, por debajo del 55 % de su vida |
| Armado | 45 % de los golpes fuertes: pierde el brazo de la herramienta y su alcance |

Sin un brazo, el caminante y el bruto hacen el 65 % de su daño; el armado, el 50 %. Con el último golpe puede salir volando la cabeza, un brazo o una pierna: 80 % si es fuerte y 35 % si es ligero. Las piezas rebotan, se quedan 7 s y se hunden.

No hay sangre: el corte es de madera y saltan astillas. Es la opción elegida para un público desde 13 años.

El saltador, el escupidor y el acorazado también se desarman.

Las partidas no dan COINS. Los récords se guardan en el dispositivo, también si Android cierra la aplicación en segundo plano.

El tercer golpe seguido hace un 60 % más de daño y empuja más lejos. Esquivar protege durante 0,4 s. Junto a la hoguera se recupera 1 de vida cada 1,2 s, solo entre hordas; bajo techo, cada 5 s y en cualquier momento.

## Cómo se mueve el superviviente

| Situación | Movimiento |
| --- | --- |
| Andar | Camina, trota o corre según el joystick, con las manos libres, con algo pesado o con el arco |
| Cuchillo | Estocada, tajo y remate |
| Bate | De un lado, del otro y desde arriba |
| Hacha | Dos tajos cruzados y uno con todo el cuerpo |
| Martillo | Golpes lentos de arriba abajo |
| Arco | Tensa, suelta y vuelve a cargar |
| Sin arma | Tres puñetazos |
| Trabajar | Talar con el hacha o el bate, picar con el pico, cortar con el cuchillo, recoger plantas con las manos y tirar de lo que se resiste si no hay herramienta |
| Embestida, giro y furia | Salto con el arma por delante o por encima de la cabeza, vuelta entera con el brazo extendido y el grito de la furia |
| Lo demás | Recoger, comer, reparar, registrar, empujar, rodar, forcejear, recibir un golpe, cansarse, celebrar y caer |

El daño y el material llegan cuando la herramienta toca, no al pulsar el botón. Las reglas están en `Scripts/Core/SurvivorMoves.cs` y las animaciones en `art/blender/moves.py`.

## Fabricación

| Objeto | Materiales | Lugar |
| --- | --- | --- |
| Cuchillo | 2 piedra, 1 madera, 1 fibra | Mochila |
| Bate | 6 madera, 2 fibra | Mochila |
| 5 flechas | 1 madera, 1 piedra | Mochila |
| Hacha | 4 madera, 3 piedra, 2 fibra | Banco |
| Martillo | 3 madera, 4 piedra, 2 chatarra | Banco |
| Arco | 5 madera, 4 fibra | Banco |

Las armas se gastan y se reparan por la mitad de sus materiales. El hacha da el doble de madera, el pico el doble de piedra y chatarra, y el martillo repara más. «Soltar» deja el objeto en el suelo, con su desgaste.

## Construcción

Se construye entre hordas, dentro del claro marcado.

| Pieza | Materiales | Condición |
| --- | --- | --- |
| Pared | 8 madera | |
| Pared con hueco | 7 madera | |
| Puerta | 5 madera, 1 chatarra | Una pared con hueco |
| Techo | 6 madera, 2 fibra | Dos paredes debajo |
| Barricada | 4 madera | |

La vista previa verde indica que la pieza cabe y la roja que no, con el motivo escrito. Quitar una pieza devuelve la mitad del material. Reparar cuesta 2 de madera. Las paredes y las puertas cerradas detienen los golpes de ambos lados; por encima de una barricada sí se puede golpear.

## Modalidad de supervivencia acordada

Zombie Survival será una partida de supervivencia en un bosque nocturno organizada en rondas de hordas. El ciclo alterna preparación y peligro: explorar y recoger recursos del suelo, talar árboles, fabricar o mejorar equipo y preparar el refugio; después defenderse de la horda y aprovechar el descanso para recuperarse y prepararse para la siguiente.

- La primera ronda será fácil y servirá para aprender, reunir recursos y prepararse para una horda pequeña.
- Cada ronda posterior será gradualmente más difícil, elevando la presión sin volver la partida injusta. La progresión puede aumentar la cantidad o resistencia de los zombis y se calibrará jugando.
- La exploración y la recolección son actividades centrales, no solo matar zombis. Los materiales del concepto incluyen madera, piedra, fibra, chatarra y comida.
- Los zombis pueden dañar el refugio; construir, reforzar y reparar deben ser decisiones útiles para sobrevivir.
- El propietario pidió el 29 de diciembre de 2026 un minuto entre hordas como máximo (antes eran 3) y que la primera ya fuera un poco difícil. La cuenta está en `HordeRest`.

