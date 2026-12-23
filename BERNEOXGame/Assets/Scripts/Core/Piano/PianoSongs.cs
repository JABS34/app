using System.Collections.Generic;
using System.Linq;

namespace Berneox.Piano
{
    /// <summary>
    /// The repertoire, by albums and from the easiest to the hardest in each one. Every piece is in the public
    /// domain: either nobody knows who wrote it or its author died more than a century ago, and the tests check
    /// it. These arrangements were written for BERNEOX. Before adding a piece read docs/juegos/PIANO.md.
    /// </summary>
    public static class PianoSongs
    {
        /// <summary>The last year in which an author may have died: no country protects a work for longer than a century.</summary>
        public const int LastYear = 1925;

        public static readonly IReadOnlyList<PianoSong> All = new[]
        {
            // ---- Primeras notas

            new PianoSong(PianoAlbum.Start, "alegria", "Himno a la alegría", "Beethoven", 1827, 0, 2.5, 4, PianoHand.March,
                @"F#4 F#4 G4 A4 | A4 G4 F#4 E4 | D4 D4 E4 F#4 | F#4*3,E4:2 E4:2 |
                  F#4 F#4 G4 A4 | A4 G4 F#4 E4 | D4 D4 E4 F#4 | E4*3,D4:2 D4:2 |
                  E4 E4 F#4 D4 | E4 F#4,G4 F#4 D4 | E4 F#4,G4 F#4 E4 | D4 E4 A3:2 |
                  F#4 F#4 G4 A4 | A4 G4 F#4 E4 | D4 D4 E4 F#4 | E4*3,D4:2 D4:2",
                @"D | A | D | D A | D | A | D | A D | A D | A D | A D | E A | D | A | D | A D"),

            new PianoSong(PianoAlbum.Start, "estrellita", "Estrellita", "Tradicional francesa", 0, 0, 2.7, 4, PianoHand.Broken,
                @"C5 C5 G5 G5 | A5 A5 G5:2 | F5 F5 E5 E5 | D5 D5 C5:2 | G5 G5 F5 F5 | E5 E5 D5:2 | G5 G5 F5 F5 | E5 E5 D5:2 |
                  C5 C5 G5 G5 | A5 A5 G5:2 | F5 F5 E5 E5 | D5 D5 C5:2",
                @"C | F C | F C | G C | C F | C G | C F | C G | C | F C | F C | G C"),

            new PianoSong(PianoAlbum.Start, "martinillo", "Martinillo", "Tradicional francesa", 0, 0, 2.8, 4, PianoHand.March,
                @"C4 D4 E4 C4 | C4 D4 E4 C4 | E4 F4 G4:2 | E4 F4 G4:2 | G4,A4 G4,F4 E4 C4 | G4,A4 G4,F4 E4 C4 | C4 G3 C4:2 | C4 G3 C4:2 |
                  C5 D5 E5 C5 | C5 D5 E5 C5 | E5 F5 G5:2 | E5 F5 G5:2 | G5,A5 G5,F5 E5 C5 | G5,A5 G5,F5 E5 C5 | C5 G4 C5:2 | C5 G4 C5:2",
                @"C | C | C | C | C | C | C G | C | C | C | C | C | C | C | C G | C"),

            new PianoSong(PianoAlbum.Start, "sorpresa", "Sinfonía de la sorpresa", "Haydn", 1809, 1, 2.8, 4, PianoHand.March,
                @"C5 C5 E5 E5 | G5 G5 E5:2 | F5 F5 D5 D5 | B4 B4 G4:2 | C5 C5 E5 E5 | G5 G5 E5:2 | C6 C6 F#5 F#5 | G5:4 |
                  C4 C4 E4 E4 | G4 G4 E4:2 | F4 F4 D4 D4 | B3 B3 G3:2 | C4 C4 E4 E4 | G4 G4 E4:2 | C5 C5 F#4 F#4 | G4:4",
                @"C | C | G | G | C | C | C D | G | C | C | G | G | C | C | C D | G"),

            new PianoSong(PianoAlbum.Start, "nana", "Canción de cuna", "Brahms", 1897, 3, 2.9, 6, PianoHand.Rise,
                @"E4 E4 | G4:3 E4 E4:2 | G4:4 E4 G4 | C5:2 B4:3 A4 | A4:2 G4:2 D4 E4 | F4:2 D4:2 D4 E4 | F4:4 D4 F4 | B4 A4 G4:2 B4:2 | C5:4 C4 C4 |
                  C5:4 A4 F4 | G4:4 E4 C4 | F4:2 G4:2 A4:2 | G4:4 C4 C4 | C5:4 A4 F4 | G4:4 E4 C4 | F4:2 E4:2 D4:2 | C4:4",
                @"- | C | C | C | G | G | G | G | C | F | C | G | C | F | C | G | C"),

            // ---- Del mundo

            new PianoSong(PianoAlbum.World, "santos", "Cuando los santos marchan", "Tradicional de Estados Unidos", 0, 0, 2.9, 4, PianoHand.March,
                @"C4 E4 F4 | G4:2 C5 A4 | G4 C4 E4 F4 | G4:2 C5 A4 | G4 C4 E4 F4 | G4:2 E4:2 | C4:2 E4:2 | D4:4 | -:1 E4 E4 D4 |
                  C4:3 C4 | E4:2 G4:2 | G4 F4:3 | -:2 E4 F4 | G4:2 E4:2 | C4:2 D4:2 | C4:1",
                @"- | C | C | C | C | C | C | G | G | C | C | F | F | C | G | C"),

            new PianoSong(PianoAlbum.World, "sakura", "Sakura", "Tradicional japonesa", 0, 2, 2.5, 4, PianoHand.Broken,
                @"A4 A4 B4:2 | A4 A4 B4:2 | A4 B4 C5 B4 | A4 B4,A4 F4:2 | E4 C4 E4 F4 | E4 E4,C4 B3:2 | A4 B4 C5 B4 |
                  A4 B4,A4 F4:2 | E4 C4 E4 F4 | E4 E4,C4 B3:2 | A4 A4 B4:2 | A4 A4 B4:2 | E4 F4 B4,A4 F4 | E4:4",
                @"Am | Am | Am | F | Am | Em | Am | F | Am | Em | Am | Am | F | Em"),

            new PianoSong(PianoAlbum.World, "susana", "Oh, Susana", "Foster", 1864, 3, 3.3, 4, PianoHand.March,
                @"C5 D5 | E5 G5 G5 A5 | G5 E5 C5 D5 | E5 E5 D5 C5 | D5:2 C5 D5 | E5 G5 G5 A5 | G5 E5 C5 D5 | E5 E5 D5 D5 | C5:4 |
                  F5:2 F5:2 | A5 A5:2 A5 | G5 G5 E5 C5 | D5:2 C5 D5 | E5 G5 G5 A5 | G5 E5 C5 D5 | E5 E5 D5 D5 | C5:2",
                @"- | C | C | C | G | C | C | C G | C | F | F | C | G | C | C | C G | C"),

            new PianoSong(PianoAlbum.World, "greensleeves", "Greensleeves", "Tradicional inglesa", 0, 4, 3.1, 6, PianoHand.Rise,
                @"A4 | C5:2 D5 E5*3,F5:2 E5 | D5:2 B4 G4*3,A4:2 B4 | C5:2 A4 A4*3,G#4:2 A4 | B4:2 G#4 E4:2 A4 |
                  C5:2 D5 E5*3,F5:2 E5 | D5:2 B4 G4*3,A4:2 B4 | C5*3,B4:2 A4 G#4*3,F#4:2 G#4 | A4:3 A4:3 |
                  G5:3 G5*3,F#5:2 E5 | D5:2 B4 G4*3,A4:2 B4 | C5:2 A4 A4*3,G#4:2 A4 | B4:2 G#4 E4:3 |
                  G5:3 G5*3,F#5:2 E5 | D5:2 B4 G4*3,A4:2 B4 | C5*3,B4:2 A4 G#4*3,F#4:2 G#4 | A4:5",
                @"- | Am | G | Am | E | Am | G | Am E | Am | C | G | Am | E | C | G | Am E | Am"),

            new PianoSong(PianoAlbum.World, "yankee", "Yankee Doodle", "Tradicional de Estados Unidos", 0, 5, 3.6, 4, PianoHand.March,
                @"D5 D5 E5 F#5 | D5 F#5 E5:2 | D5 D5 E5 F#5 | D5:2 C#5:2 | D5 D5 E5 F#5 | G5 F#5 E5 D5 | C#5 A4 B4 C#5 | D5:2 D5:2 |
                  B4*3,C#5:2 B4 A4 | B4 C#5 D5:2 | A4*3,B4:2 A4 G4 | F#4:2 A4:2 | B4*3,C#5:2 B4 A4 | B4 C#5 D5 B4 | A4 D5 C#5 E5 | D5:2 D5:2",
                @"D | D A | D | D A | D | G | A | D | G | G D | D | D | G | G | D A | D"),

            new PianoSong(PianoAlbum.World, "auld", "Auld Lang Syne", "Tradicional escocesa", 0, 7, 2.6, 4, PianoHand.March,
                @"C4 | F4*3,F4:2 F4 A4 | G4*3,F4:2 G4 A4 | F4*3,F4:2 A4 C5 | D5:3 D5 | C5*3,A4:2 A4 F4 | G4*3,F4:2 G4 A4 | F4*3,D4:2 D4 C4 | F4:3 D5 |
                  C5*3,A4:2 A4 F4 | G4*3,F4:2 G4 D5 | C5*3,A4:2 A4 C5 | D5:3 F5 | C5*3,A4:2 A4 F4 | G4*3,F4:2 G4 A4 | F4*3,D4:2 D4 C4 | F4:3",
                @"- | F | C | F | A# | F | C | A# C | F | F | C | F | A# | F | C | A# C | F"),

            new PianoSong(PianoAlbum.World, "gracia", "Sublime gracia", "Tradicional de Estados Unidos", 0, 9, 3, 6, PianoHand.Rise,
                @"D4:2 | G4:4 B4 G4 | B4:4 A4:2 | G4:4 E4:2 | D4:4 D4:2 | G4:4 B4 G4 | B4:4 A4:2 | D5:6 | D5:4 B4:2 |
                  D5:3 B4 D5 B4 | G4:4 D4:2 | E4:3 G4 G4 E4 | D4:4 D4:2 | G4:4 B4 G4 | B4:4 A4:2 | G4:6 | G4:4",
                @"- | G | G | C | G | G | G | D | D | G | G | C | G | G | G D | G | G"),

            // ---- Para bailar

            new PianoSong(PianoAlbum.Dance, "cucaracha", "La cucaracha", "Tradicional mexicana", 0, 0, 3.0, 8, PianoHand.March,
                @"C4 C4 C4 | F4:3 A4:2 C4 C4 C4 | F4:3 A4:5 | F4:2 F4 E4 E4 D4 D4:2 | C4:5 C4 C4 C4 |
                  E4:3 G4:2 C4 C4 C4 | E4:3 G4:5 | C5:2 D5 C5 A#4 A4 G4:2 | F4:5 C5 C5 C5 |
                  F5:3 A5:2 C5 C5 C5 | F5:3 A5:5 | F5:2 F5 E5 E5 D5 D5:2 | C5:5 C5 C5 C5 |
                  E5:3 G5:2 C5 C5 C5 | E5:3 G5:5 | C6:2 D6 C6 A#5 A5 G5:2 | F5:5",
                @"- | F | F | F G | C | C | C | C | F | F | F | F G | C | C | C | C | F"),

            new PianoSong(PianoAlbum.Dance, "danubio", "El Danubio azul", "Johann Strauss hijo", 1899, 3, 3, 3, PianoHand.Waltz,
                @"C4 | C4 E4 G4 | G4:2 G5 | G5:2 E5 | E5:2 C4 | C4 E4 G4 | G4:2 G5 | G5:2 F5 | F5:2 B3 |
                  B3 D4 A4 | A4:2 A5 | A5:2 F5 | F5:2 B3 | B3 D4 A4 | A4:2 A5 | A5:2 E5 | E5:2 C4 |
                  C4 E4 G4 | C5:2 C6 | C6:2 G5 | G5:2 C4 | C4 E4 G4 | C5:2 C6 | C6:2 A5 | A5:2 D4 |
                  D4 F4 A4 | A4:3 | A4 F#4 G4 | E5:3 | E5 C5 E4 | E4:2 D4 | A4:2 G4 | C4:2",
                @"- | C | C | C | C | C | C | G | G | G | G | G | G | G | G | C | C | C | C | C | C | C | C | F | F | Dm | Dm | Dm | C | C | C | G | C"),

            new PianoSong(PianoAlbum.Dance, "paloma", "La paloma", "Yradier", 1865, 6, 3.9, 8, PianoHand.Tango,
                @"G4:2 | G4:8 | G4 E4:2 F4 G4:2 A4:2 | B4 C5:2 A4 B4:2 G4:2 | F4:8 | F4:6 G4:2 | D5:8 | D5 E5:2 C5 D5:2 B4:2 | C5 B4:2 A4 G4:2 F4:2 | E4:8 |
                  C5 C5:2 C5 C5:2 B4:2 | D5 D5:2 C5 B4:2 A4:2 | A4:2 G4:6 | B4 B4:2 B4 B4:2 A4:2 | A4 G4:2 G4 G4:2 A4:2 | G4 F4 E4:4",
                @"- | C | C | G | G | G | G | G | G | C | C | G | C | G | G | C"),

            new PianoSong(PianoAlbum.Dance, "entertainer", "The Entertainer", "Joplin", 1917, 14, 4.05, 8, PianoHand.Stride,
                @"D4 D#4 | E4 C5:2 E4 C5:2 E4 C5 | -:5 C5 D5 D#5 | E5 C5 D5 E5:2 B4 D5:2 | C5:6 D4 D#4 |
                  E4 C5:2 E4 C5:2 E4 C5 | -:6 A4 G4 | F#4 A4 C5 E5:2 D5 C5 A4 | D5:6 D4 D#4 |
                  E4 C5:2 E4 C5:2 E4 C5 | -:5 C5 D5 D#5 | E5 C5 D5 E5:2 B4 D5:2 | C5:6 C5 D5 |
                  E5 C5 D5 E5:2 C5 D5 C5 | E5 C5 D5 E5:2 C5 D5 C5 | E5 C5 D5 E5:2 B4 D5:2 | C5:6",
                @"- | C | F C | C G | C | C | F C | D | G | C | F C | C G | C | C | F | C G | C"),

            new PianoSong(PianoAlbum.Dance, "cancan", "Can-can", "Offenbach", 1880, 18, 3.6, 4, PianoHand.March,
                @"C5:4 | D5 F5 E5 D5 | G5:2 G5:2 | G5 A5 E5 F5 | D5:2 D5:2 | D5 F5 E5 D5 | C5 C6 B5 A5 | G5 F5 E5 D5 |
                  C5:4 | D5 F5 E5 D5 | G5:2 G5:2 | G5 A5 E5 F5 | D5:2 D5:2 | D5 F5 E5 D5 | C5 G5 D5 E5 | C5:2 G5:2",
                @"C | G | C | C G | G | G | C | G | C | G | C | C G | G | G | C G | C"),

            // ---- Navidad

            new PianoSong(PianoAlbum.Christmas, "cascabeles", "Cascabeles", "Pierpont", 1893, 0, 2.7, 4, PianoHand.March,
                @"B4 B4 B4:2 | B4 B4 B4:2 | B4 D5 G4*3,A4:2 | B4:4 |
                  C5 C5 C5*3,C5:2 | C5 B4 B4 B4,B4 | B4 A4 A4 B4 | A4:2 D5:2 |
                  B4 B4 B4:2 | B4 B4 B4:2 | B4 D5 G4*3,A4:2 | B4:4 |
                  C5 C5 C5*3,C5:2 | C5 B4 B4 B4,B4 | D5 D5 C5 A4 | G4:4",
                @"G | G | G | G | C | G | A | D | G | G | G | G | C | G | D | G"),

            new PianoSong(PianoAlbum.Christmas, "noche", "Noche de paz", "Gruber", 1863, 0, 2.3, 3, PianoHand.Rise,
                @"D5*3,E5:2 D5 | B4:3 | D5*3,E5:2 D5 | B4:3 | A5:2 A5 | F#5:3 | G5:2 G5 | D5:3 | E5:2 E5 | G5*3,F#5:2 E5 | D5*3,E5:2 D5 | B4:3 |
                  E5:2 E5 | G5*3,F#5:2 E5 | D5*3,E5:2 D5 | B4:3 | A5:2 A5 | C6*3,A5:2 F#5 | G5:3 | B5:3 | G5 D5 B4 | D5*3,C5:2 A4 | G4:3 | G4:3",
                @"G | G | G | G | D | D | G | G | C | C | G | G | C | C | G | G | D | D | G | G | G | D | G | G"),

            new PianoSong(PianoAlbum.Christmas, "arbol", "Oh, árbol de Navidad", "Tradicional alemana", 0, 2, 3.2, 6, PianoHand.March,
                @"C4 | F4*3,F4:2 F4:3 G4 | A4*3,A4:2 A4:3 A4 | G4 A4 A#4:2 E4:2 | G4:2 F4:2 -:1 C4 | F4*3,F4:2 F4:3 G4 | A4*3,A4:2 A4:3 A4 | G4 A4 A#4:2 E4:2 | G4:2 F4:2 -:1 C5 |
                  C5 A4 D5:3 C5 | C5*3,A#4:2 A#4:3 A#4 | A#4 G4 C5:3 A#4 | A#4*3,A4:2 A4:2 -:1 C4 | F4*3,F4:2 F4:3 G4 | A4*3,A4:2 A4:3 A4 | G4 A4 A#4:2 E4:2 | G4:2 F4:3",
                @"- | F | F | C | C F | F | F | C | C F | F A# | C | C | F | F | F | C | C F"),

            new PianoSong(PianoAlbum.Christmas, "fideles", "Adeste fideles", "Wade", 1786, 4, 2.8, 4, PianoHand.March,
                @"G4 | G4:2 D4 G4 | A4:2 D4:2 | B4 A4 B4 C5 | B4:2 A4 G4 | G4:2 F#4 E4 | F#4 G4 A4 B4 | F#4:2 E4*3,D4:2 | D4:4 | D5:2 C5 B4 | C5:2 B4:2 | A4 B4 G4 A4 |
                  F#4*3,E4:2 D4 G4 | G4 F#4 G4 A4 | G4:2 D4 B4 | B4 A4 B4 C5 | B4:2 A4 B4 | C5 B4 A4 G4 | F#4:2 G4 C5 | B4:2 A4*3,G4:2 | G4:3",
                @"- | G | D | G | G | Em A | D G | D A | D | G | Am G | D Em | D | G | G | G | G D | Am Em | D C | G D | G"),

            new PianoSong(PianoAlbum.Christmas, "mundo", "Al mundo paz", "Mason", 1872, 6, 3.2, 4, PianoHand.March,
                @"D5:2 C#5*3,B4:2 | A4:3 G4 | F#4:2 E4:2 | D4:3 A4 | B4:3 B4 | C#5:3 C#5 | D5:3 D5 | D5 C#5 B4 A4 | A4*3,G4:2 F#4 D5 | D5 C#5 B4 A4 |
                  A4*3,G4:2 F#4 F#4 | F#4 F#4 F#4 F#4,G4 | A4:3 G4,F#4 | E4 E4 E4 E4,F#4 | G4:3 F#4,E4 | D4 D5:2 B4 | A4*3,G4:2 F#4 G4 | F#4:2 E4:2 | D4:4",
                @"D | D | D A | D | G | A | D | D | D | D | D | D | D | A | A | D | D | D A | D"),

            new PianoSong(PianoAlbum.Christmas, "deck", "Deck the Halls", "Tradicional galesa", 0, 8, 3.9, 8, PianoHand.March,
                @"C5:3 A#4 A4:2 G4:2 | F4:2 G4:2 A4:2 F4:2 | G4 A4 A#4 G4 A4:3 G4 | F4:2 E4:2 F4:4 | C5:3 A#4 A4:2 G4:2 | F4:2 G4:2 A4:2 F4:2 | G4 A4 A#4 G4 A4:3 G4 | F4:2 E4:2 F4:4 |
                  G4:3 A4 A#4:2 G4:2 | A4:3 A#4 C5:2 G4:2 | A4 B4 C5:2 D5 E5 F5:2 | E5:2 D5:2 C5:4 | C5:3 A#4 A4:2 G4:2 | F4:2 G4:2 A4:2 F4:2 | D5 D5 D5 D5 C5:3 A#4 | A4:2 G4:2 F4:4",
                @"F | F | C F | C F | F | F | C F | C F | C | F C | F | C | F | F | A# F | C F"),

            // ---- Los clásicos

            new PianoSong(PianoAlbum.Classics, "elisa", "Para Elisa", "Beethoven", 1827, 0, 3.0, 6, PianoHand.Rise,
                @"E5 D#5 | E5 D#5 E5 B4 D5 C5 | A4:3 C4 E4 A4 | B4:3 E4 G#4 B4 | C5:3 E4 E5 D#5 |
                  E5 D#5 E5 B4 D5 C5 | A4:3 C4 E4 A4 | B4:3 E4 C5 B4 | A4:3 B4 C5 D5 |
                  E5:3 G4 F5 E5 | D5:3 F4 E5 D5 | C5:3 E4 D5 C5 | B4:3 E4 E5 D#5 |
                  E5 D#5 E5 B4 D5 C5 | A4:3 C4 E4 A4 | B4:3 E4 C5 B4 | A4:4",
                @"- | - | Am | E | Am | - | Am | E | Am | C | G | Am | E | - | Am | E | Am"),

            new PianoSong(PianoAlbum.Classics, "minueto", "Minueto en sol", "Petzold", 1733, 2, 3.2, 6, PianoHand.Broken,
                @"D5:2 G4 A4 B4 C5 | D5:2 G4:2 G4:2 | E5:2 C5 D5 E5 F#5 | G5:2 G4:2 G4:2 |
                  C5:2 D5 C5 B4 A4 | B4:2 C5 B4 A4 G4 | F#4:2 G4 A4 B4 G4 | A4:6 |
                  D5:2 G4 A4 B4 C5 | D5:2 G4:2 G4:2 | E5:2 C5 D5 E5 F#5 | G5:2 G4:2 G4:2 |
                  C5:2 D5 C5 B4 A4 | B4:2 C5 B4 A4 G4 | A4:2 B4 A4 G4 F#4 | G4:6",
                @"G | G | C | G | Am | G | D | D | G | G | C | G | Am | G | D | G"),

            new PianoSong(PianoAlbum.Classics, "serenata", "Pequeña serenata nocturna", "Mozart", 1791, 6, 3.9, 8, PianoHand.Stride,
                @"G5:2 -:1 D5 G5:2 -:1 D5 | G5 D5 G5 B5 D6:2 -:2 | C6:2 -:1 A5 C6:2 -:1 A5 | C6 A5 F#5 A5 D5:2 -:2 | G5:2 G5:3 B5 A5 G5 | G5 F#5 F#5:3 A5 C6 F#5 | A5 G5 G5:3 B5 A5 G5 |
                  G5 F#5 F#5:3 A5 C6 F#5 | G5 G5 F#5 E5,F#5 G5 G5 A5 G5,A5 | B5 B5 C6 B5,C6 D6:2 -:2 | D5:4 E5:4 | C5:2 C5:2 B4:2 B4:2 | A4:2 A4:2 G4 F#4 E4 F#4 | G4:2 A4:2 B4:2 -:2",
                @"G | G | D | D | G | D | G | D | G | G | G C | Am G | D | G"),

            new PianoSong(PianoAlbum.Classics, "sinfonia40", "Sinfonía número 40", "Mozart", 1791, 10, 3.9, 8, PianoHand.Stride,
                @"D#5 D5 | D5:2 D#5 D5 D5:2 D#5 D5 | D5:2 A#5:2 -:2 A#5 A5 | G5:2 G5 F5 D#5:2 D#5 D5 | C5:2 C5:2 -:2 D5 C5 | C5:2 D5 C5 C5:2 D5 C5 | C5:2 A5:2 -:2 A5 G5 |
                  F#5:2 F#5 D#5 D5:2 D5 C5 | A#4:2 A#4:2 -:2",
                @"- | Gm | Gm | Gm Cm | Cm | Cm | D | D | Gm"),

            new PianoSong(PianoAlbum.Classics, "preludio", "Preludio en do", "Bach", 1750, 12, 3.6, 8, PianoHand.Hold,
                @"C4 E4 G4 C5 E5 G4 C5 E5 | C4 D4 A4 D5 F5 A4 D5 F5 | B3 D4 G4 D5 F5 G4 D5 F5 | C4 E4 G4 C5 E5 G4 C5 E5 |
                  C4 E4 A4 E5 A5 A4 E5 A5 | C4 D4 F#4 A4 D5 F#4 A4 D5 | B3 D4 G4 D5 G5 G4 D5 G5 | B3 C4 E4 G4 C5 E4 G4 C5 |
                  A3 C4 E4 G4 C5 E4 G4 C5 | D4 A4 D5 F#5 C6 D5 F#5 C6 | G4 B4 D5 G5 B5 D5 G5 B5 | B3 D4 G4 D5 F5 G4 D5 F5",
                @"C | Dm | G | C | Am | D | G | C | Am | D | G | G"),

            new PianoSong(PianoAlbum.Classics, "jesus", "Jesús, alegría de los hombres", "Bach", 1750, 14, 3.2, 9, PianoHand.Hold,
                @"G4 A4 B4 D5 C5 C5 E5 D5 | D5 G5 F#5 G5 D5 B4 G4 A4 B4 | C5 D5 E5 D5 C5 B4 A4 B4 G4 | F#4 G4 A4 D4 F#4 A4 C5 B4 A4 | B4 G4 A4 B4 D5 C5 C5 E5 D5 |
                  D5 G5 F#5 G5 D5 B4 G4 A4 B4 | E4 D5 C5 B4 A4 G4 D4 G4 F#4 | G4:1",
                @"- | G G Em | C G Am | D D D | G G Am | G G Em | C G D | G"),

            new PianoSong(PianoAlbum.Classics, "primavera", "La primavera", "Vivaldi", 1741, 15, 3.5, 8, PianoHand.March,
                @"E5 | G#5 G#5 G#5 F#5,E5 B5:3 B5,A5 | G#5 G#5 G#5 F#5,E5 B5:3 B5,A5 | G#5 A5,B5 A5 G#5 F#5 D#5 B4 E5 |
                  G#5 G#5 G#5 F#5,E5 B5:3 B5,A5 | G#5 G#5 G#5 F#5,E5 B5:3 B5,A5 | G#5 A5,B5 A5 G#5 F#5:3 E5 |
                  B5 A5,G#5 A5 B5 C#6 B5:2 E5 | B5 A5,G#5 A5 B5 C#6 B5:2 E5 | C#6 B5 A5 G#5 F#5*3,E5:2 F#5:2 | E5:3 B4 E5:3",
                @"- | E | E | E B | E | E | E B | E A | E A | A B | E"),

            new PianoSong(PianoAlbum.Classics, "otono", "El otoño", "Vivaldi", 1741, 19, 3.8, 8, PianoHand.Stride,
                @"A5 A5 A5 A#5 A5:2 A5 A#5 | A5 A5 A5 A5 A#5:2 A5 A#5 | A5 G5,A5 A#5 A5 G5:4 | A4 A4 A4 A#4 A4:2 A4 A#4 | A4 A4 A4 A#4 A4:2 A4 A#4 | A4 G4,A4 A#4 A4 G4:4 |
                  A5 A5 A5 C6 D5:2 D5 D5 | G5 G5 G5 A#5 C5:2 C5 F5 | A5 A5 A5 A#5 A5 A5 A5 A#5 | A5 A5 A5 A#5 A5 G5,A5 A#5 G5 | F5:4 -:4",
                @"F | F A# | F C | F | F | F C | F A# | C F | F | F C | F"),

            new PianoSong(PianoAlbum.Classics, "canon", "Canon en re", "Pachelbel", 1706, 21, 3.8, 8, PianoHand.Broken,
                @"F#5:4 E5:4 | D5:4 C#5:4 | B4:4 A4:4 | B4:4 C#5:4 |
                  D4:2 F#4:2 A4:2 G4:2 | F#4:2 D4:2 F#4:2 E4:2 | D4:2 B3:2 D4:2 A4:2 | G4:2 B4:2 A4:2 G4:2 |
                  A5 F#5,G5 A5 F#5,G5 A5,A4 B4,C#5 D5,E5 F#5,G5 | F#5 D5,E5 F#5 F#4,G4 A4,B4 A4,G4 A4,F#4 G4,A4 |
                  G4 B4,A4 G4 F#4,E4 F#4,E4 D4,E4 F#4,G4 A4,B4 | G4 B4,A4 B4 C#5,D5 A4,B4 C#5,D5 E5,F#5 G5,A5",
                @"D A | Bm F#m | G D | G A | D A | Bm F#m | G D | G A | D A | Bm F#m | G D | G A"),

            new PianoSong(PianoAlbum.Classics, "turca", "Marcha turca", "Mozart", 1791, 24, 4.1, 8, PianoHand.March,
                @"B4 A4 G#4 A4 | C5:4 D5 C5 B4 C5 | E5:4 F5 E5 D#5 E5 | B5 A5 G#5 A5 B5 A5 G#5 A5 | C6:4 A5:2 C6:2 |
                  B5:2 A5:2 G5:2 A5:2 | B5:2 A5:2 G5:2 A5:2 | B5:2 A5:2 G5:2 F#5:2 | E5:4 E5:2 F5:2 |
                  G5:2 G5:2 A5 G5 F5 E5 | D5:4 E5:2 F5:2 | G5:2 G5:2 A5 G5 F5 E5 | D5:4 C5:2 D5:2 |
                  E5:2 E5:2 F5 E5 D5 C5 | B4:4 C5:2 D5:2 | E5:2 E5:2 F5 E5 D5 C5 | B4:4",
                @"- | Am | Am | Am | Am | Em | Em | Em B | Em C | C | G | C | G | Am | E | Am | E"),

            new PianoSong(PianoAlbum.Classics, "invierno", "El invierno", "Vivaldi", 1741, 27, 3.3, 8, PianoHand.Broken,
                @"D5:2 A5 G5 F#5:2 E5 D5 | E5:2 A4:2 -:2 A4:2 | G5 F#5 E5 D5 C#5:2 G5:2 | G5:2 F#5:2 -:2 F#5:2 | E5:2 F#5 G5 A5:2 B5 C#6 | D5:2 E5 F#5 G5:2 A5 B5 | C#5:2 D5 E5 F#5:2 G5 A5 |
                  B4:2 C#5 D5 E5:2 F#5 D5 | C#5:4 -:2 C#5 D5 | E5 C#5 B4 A4 F#5 G5 A5 F#5 | E5:2 A4:2 -:2 E5 A5 | F#5:2 E5 D5 C#5*3,D5:4 | D5:8",
                @"D | A | A | D | A | D G | A D | G A | A | A D | A | D A | D"),

            // ---- Gran orquesta

            new PianoSong(PianoAlbum.Stage, "toreador", "Canción del toreador", "Bizet", 1875, 0, 3.2, 4, PianoHand.March,
                @"C5:2 D5*3,C5:2 | A4:2 A4:2 | A4*3,G4:2 A4*3,A#4:2 | A4:4 | A#4:2 G4*3,C5:2 | A4:4 | F4:2 D4*3,G4:2 | C4:4 | G4:4 | G4 D5 C5 A#4 | A4 G4 A4 A#4 | A4:4 |
                  E4:2 A4:2 | A4:2 G#4*3,B4:2 | E5:4 | E5 D5,E5,D5 C5 D5 | G4 A4 A#4:2 | A#4 A4,A#4,A4 F4 D5 | C5:4 | F4,G4,F4:2 C4 A#4 | A4:2 F4:2",
                @"F | F | F | F | C | F | Dm G | C | C | C | F | F | Am | E | Am | G | Gm | F | C | C | F"),

            new PianoSong(PianoAlbum.Stage, "donna", "La donna è mobile", "Verdi", 1901, 5, 3.4, 3, PianoHand.Waltz,
                @"D5 D5 D5 | F5*3,D#5 C5:2 | C5 C5 C5 | D#5*3,D5 A#4:2 | D5 C5 A#4 | A#4*3,A4 A4:2 | C5 A#4 G4 | G4*3,F4 F4:2 | D5 D5 D5 | F5*3,D#5 C5:2 | C5 C5 C5 | D#5*3,D5 A#4:2 |
                  D5 C5 A#4 | A#4*3,A4 A4:2 | C5 A#4 G4 | G4*3,F4 F4:2 | C5*3,D5 C5 C5 | F5 C5:2 | D5*3,D#5 D5 D5 | G5 D5:2 | F5*3,G5 F5 F5 | G5:2 F5 | D#5,F5,D#5 D5 C5 | A#4:3",
                @"A# | F | F | A# | A# | F | F | F | A# | F | F | A# | A# | F | F | F | F | F | A# | Gm | A# | D# | Cm | A#"),

            new PianoSong(PianoAlbum.Stage, "nupcial", "Marcha nupcial", "Mendelssohn", 1847, 8, 2.9, 4, PianoHand.March,
                @"C5,C5,C5 | C5:3 C5,C5,C5 | C5:3 C5,C5,C5 | E5 E5,E5,E5 E5 E5,E5,E5 | G5 G5,G5,G5 G5 G5,G5,G5 | C6:2 B5*3,F#5:2 | A5 G5 F5 D5 | C5:2 D5 G4*3,D5 | E5 C4,E4 G4,C5 E5,G5 |
                  C6:2 B5*3,F#5:2 | A5 G5 F5 D5 | C5:2 E5 D5*3,E5 | D5:2 C5:2 | E5 D5 B4 G4 | G4:2 C5 E5 | E5 D5 B4 G4 | G4:2 E5 G5 | G5:2 F5 E5 | D5 C#5*3,E5 D5 A4*3,C5 | B4 G5 A5 B5 |
                  C6:2 B5*3,F#5:2 | A5 G5 F5 D5 | C5:2 E5 D5*3,E5 | C5:3",
                @"- | C | C | C | C | Am B | Em F | C G | C | Am B | Em F | C G | G C | G | C | G | C | C | D | G | Am B | Em F | C G | C"),

            new PianoSong(PianoAlbum.Stage, "brindis", "Brindis de La traviata", "Verdi", 1901, 11, 3.8, 3, PianoHand.Waltz,
                @"F4 | D5:3 | -:1 F4 D5 | D5 F4 D5 | D5*3,D#5 C#5 D5 | F5:3 | -:1 D#5 D5 | C5*3,D5 C5,B4 C5,D5 | C5*3,D5 C5,B4 C5,D5 | C5:2 A#4 | F4:2 F4 | D5:3 | -:1 F4 D5 | D5 F4 D5 | D5*3,D#5 C#5 D5 | F5:3 |
                  -:1 D#5 D5 | C5*3,D5 C5,B4 C5,D5 | C5*3,D5 C5,B4 C5,D5 | A#4:3 | -:2 A#4 | D#5:2 D#5 | D#5*3,F5 D#5,D5 D#5,F5 | D#5:2 D5 | D5:2 F4 | C5:2 C5 | C5*3,D5 C5,B4 C5,D5 | C5:3 |
                  -:2 A#4 | D#5:2 D#5 | D#5*3,F5 D#5,D5 D#5,F5 | D#5:3 | D5:2 F5 | A4:2 A4 | A4*3,A#4 A4,G#4 A4,A#4 | A4:3 | C5:2",
                @"- | A# | A# | A# | A# | A# | A# | F | F | F | F | A# | A# | A# | A# | A# | A# | F | F | A# | A# | D# | D# | A# | A# | F | F | F | A# | D# | D# | D# | A# | F | F | F | F"),

            new PianoSong(PianoAlbum.Stage, "amanecer", "La mañana", "Grieg", 1907, 13, 2.7, 6, PianoHand.Rise,
                @"B5 G#5 F#5 E5 F#5 G#5 | B5 G#5 F#5 E5 F#5,G#5 F#5,G#5 | B5 G#5 B5 C#6 G#5 C#6 | B5 G#5 F#5 E5:3 | D#5 C5 A#4 G#4 A#4 C5 | D#5 C5 A#4 G#4 A#4,C5 A#4,C5 | D#5 C5 D#5 F5 C5 F5 | D#5 C5 A#4 G#4:3 |
                  B4 G#4 F#4 E4 F#4 G#4 | B4 G#4 F#4 E4 F#4,G#4 F#4,G#4 | B4 G#4 B4 C#5 G#4 C#5 | B4 G#4 F#4 E4:3",
                @"E | E | E C#m | E | G# | G# | G# Fm | G# | E | E | E C#m | E"),

            new PianoSong(PianoAlbum.Stage, "quinta", "Quinta sinfonía", "Beethoven", 1827, 16, 3.8, 4, PianoHand.Hold,
                @"G4 G4 G4 | D#4:4 | -:1 F4 F4 F4 | D4:4 | -:1 G4 G4 G4 | D#4 G#4 G#4 G#4 | G4 D#5 D#5 D#5 | C5:4 | -:1 G4 G4 G4 | D4 G#4 G#4 G#4 | G4 F5 F5 F5 | D5:4 | -:1 G5 G5 F5 | D#5 D#4 D#4 F4 |
                  D5 G5 G5 F5 | D#5 D#4 D#4 F4 | D5 G5 G5 F5 | D#5:4 | C5:4 | G5:4 | C4 C4 C4 D#4 | D#4 D4 D4 F4 | F4 E4 E4 G4 | G4 F4 F4 G#4 | G#4 G4 G4 A#4 | A#4 G#4 G#4 C5 |
                  C5 B4 B4 D5 | C5 D#5 D#5 D#5 | C5 G4 G4 G4 | D#4:1",
                @"- | Cm | - | G | - | Cm | Cm | Cm | - | G | G | G | G | Cm | G | Cm | G | Cm | Cm | G | Cm | G | C | Fm | D# | G# | G | Cm | Cm | Cm"),

            new PianoSong(PianoAlbum.Stage, "nuevomundo", "Sinfonía del Nuevo Mundo", "Dvořák", 1904, 20, 3.4, 4, PianoHand.March,
                @"B3*3,C4:4 | B3*3,C4:4 | B3,C4:2 B3,C4:2 | B3,C4 B3,C#4 B3,D#4 B3,E4 | B3,F#4 B3,G4 B3,A4 B3,A#4 | E5:2 F#5 G5 | F#5*3,E5:2 E5:2 | E5:2 D5 B4,D5 | E5:3 E5 | E5:2 F#5 G5 | F#5*3,E5:2 E5:2 |
                  E5 G5,E5,G5 B5 B4 | E5:4 | B4:2 C5 D5 | C5*3,B4:2 B4:2 | B4:2 A4 G4,A4 | B4:3 B4 | E5:2 F#5 G5 | F#5*3,E5:2 E5:2 | E5:2 D5 B4,D5 | E5:3 E5 | E5:2 F#5 G5 | A5*6,G5,A5:2 B5:2 | G5,F#5,E5*6:2 F#5 D#5 | E5:4",
                @"- | - | - | - | B | Em | Em | Em G | Em | Em | Em | Em B | Em | G | Em | Em | B | Em | Em | Em G | Em | Em | D Em | Em B | Em"),

            new PianoSong(PianoAlbum.Stage, "valquirias", "Cabalgata de las valquirias", "Wagner", 1883, 23, 3.6, 9, PianoHand.March,
                @"B3*3,F#3:2 B3 D4:3 B3:3 | D4*3,B3:2 D4 F#4:3 D4:3 | F#4*3,D4:2 F#4 A4:3 A3:3 | D4*3,A3:2 D4 F#4:6 | B4*3,F#4:2 B4 D5:3 B4:3 | D5*3,B4:2 D5 F#5:3 D5:3 | F#5*3,D5:2 F#5 A5:3 A4:3 | D5*3,A4:2 D5 F#5:6 |
                  B4*3,F#4:2 B4 D5:2 D5 B4:2 B4 | D5*3,B4:2 D5 F#5:2 F#5 D5:2 D5 | F#5*3,D5:2 F#5 A5:2 A5 A4:2 A4 | D5*3,A4:2 D5 F#5:6",
                @"Bm | Bm | D | D | Bm | Bm | D | D | Bm | Bm | D | D"),

            new PianoSong(PianoAlbum.Stage, "tell", "Guillermo Tell", "Rossini", 1868, 26, 4, 4, PianoHand.March,
                @"B4,B4 | B4 B4,B4 B4 B4,B4 | E5 F#5 G#5 B4,B4 | B4 B4,B4 B4 B4,B4 | E5 G#5,G#5 F#5 D#5 | B4 B4,B4 B4 B4,B4 | E5 F#5 G#5 E5,G#5 | B5:2 B5,A5 G#5,F#5 | E5 G#5 E5 E4,E4 |
                  E4 E4,E4 E4 E4,E4 | A4 B4 C#5 E4,E4 | E4 E4,E4 E4 E4,E4 | A4 C#5,C#5 B4 G#4 | E4 E4,E4 E4 E4,E4 | A4 B4 C#5 A4,C#5 | E5:2 E5,D5 C#5,B4 | A4 C#5 A4 B4,B4 |
                  B4 B4,B4 B4 B4,B4 | E5 F#5 G#5 B4,B4 | B4 B4,B4 B4 B4,B4 | E5 G#5,G#5 F#5 D#5 | B4 B4,B4 B4 B4,B4 | E5 F#5 G#5 E5,G#5 | B5:2 B5,A5 G#5,F#5 | E5 G#5 E5",
                @"- | E | E | E | E B | E | E | E B | E | A | A | A | A E | A | A | A E | A | E | E | E | E B | E | E | E B | E"),

            // ---- Noche y misterio

            new PianoSong(PianoAlbum.Night, "claro", "Claro de luna", "Beethoven", 1827, 0, 2.9, 12, PianoHand.Hold,
                @"G#3 C#4 E4 G#3 C#4 E4 G#3 C#4 E4 G#3 C#4 E4 | A3 C#4 E4 A3 C#4 E4 A3 D4 F#4 A3 D4 F#4 | G#3 C4 F#4 G#3 C#4 E4 G#3 C#4 D#4 F#3 C4 D#4 | E3 G#3 C#4 G#3 C#4 E4 G#3 C#4 E4 G#4 C#4 E4,G#4 |
                  G#4 D#4 F#4 G#3 D#4 F#4 G#3 D#4 F#4 G#4 D#4 F#4,G#4 | G#4 C#4 E4 G#3 C#4 E4 A4 C#4 F#4 A3 C#4 F#4 | G#4 B3 E4 G#3 B3 E4 F#4 B3 D#4 B4 B3 D#4 | E4 B3 E4 G#3 B3 E4 G#3 B3 E4 G#3 B3 E4",
                @"C#m C#m | A D | G# G# | C#m C#m | G# G# | C#m F#m | E B | E E"),

            new PianoSong(PianoAlbum.Night, "gruta", "En la gruta del rey de la montaña", "Grieg", 1907, 6, 3.3, 8, PianoHand.March,
                @"B3 C#4 D4 E4 F#4 D4 F#4:2 | F4 C#4 F4:2 E4 C4 E4:2 | B3 C#4 D4 E4 F#4 D4 F#4 B4 | A4 F#4 D4 F#4 A4:4 |
                  F#4 G#4 A#4 B4 C#5 A#4 C#5:2 | D5 A#4 D5:2 C#5 A#4 C#5:2 | F#4 G#4 A#4 B4 C#5 A#4 C#5:2 | D5 A#4 D5:2 C#5:4 |
                  B4 C#5 D5 E5 F#5 D5 F#5:2 | F5 C#5 F5:2 E5 C5 E5:2 | B4 C#5 D5 E5 F#5 D5 F#5 B5 | A5 F#5 D5 F#5 B5:4",
                @"Bm | C# C | Bm | D | F# | F# | F# | F# | Bm | C# C | Bm | D Bm"),

            new PianoSong(PianoAlbum.Night, "gymnopedie", "Gymnopédie número 1", "Satie", 1925, 8, 1.9, 3, PianoHand.Waltz,
                @"F#5 A5 | G5 F#5 C#5 | B4 C#5 D5 | A4:3 | F#4:3 | -:1 F#5 A5 | G5 F#5 C#5 | B4 C#5 D5 | A4:3 | C#5:3 | F#5:3 | E4:3 | A4 B4 C5 | E5 D5 B4 | D5 C5 B4 | D5:3 | E5 F5 G5 | A5 C5 D5 | E5 D5 B4 | D5:1",
                @"- | D | G | D | G | G | D | G | D | F#m | Bm | Em | Am | G | G | D | C | F | G | D"),

            new PianoSong(PianoAlbum.Night, "cisnes", "El lago de los cisnes", "Chaikovski", 1893, 9, 3.1, 8, PianoHand.Broken,
                @"F#5:4 B4 C#5 D5 E5 | F#5:3 D5 F#5:3 D5 | F#5:3 B4 D5 B4 G4 D5 | B4:5 E5 D5 C#5 |
                  F#5:4 B4 C#5 D5 E5 | F#5:3 D5 F#5:3 D5 | F#5:3 B4 D5 B4 G4 D5 | B4:4 B4 C#5 D5 E5",
                @"Bm | D | Bm G | Bm F# | Bm | D | Bm G | Bm"),

            new PianoSong(PianoAlbum.Night, "nocturno", "Nocturno", "Chopin", 1849, 12, 3, 12, PianoHand.Rise,
                @"A#4 | G5:4 F5 G5 F5:3 D#5:2 A#4 | G5:2 C5 C6:2 G5 A#5:3 G#5:2 G5 | F5:3 G5:2 D5 D#5:3 C5:3 | A#4 D6 C6 A#5,G#5 G5,G#5 C5,D5 D#5:5 A#4 |
                  G5:4 F5,G5 F5,G5 F5:3 D#5:2 F5,D#5 | G5:2 B4,C5 C6:2 G5 A#5:3 G#5:2 G5 | F5:3 G5:2 D5 D#5:3 C5:3 | A#4 D6 C6 A#5,G#5 G5,G#5 C5,D5 D#5:5",
                @"- | D# D# | C Fm | A# Cm | A# D# | D# D# | C Fm | A# Cm | A# D#"),

            new PianoSong(PianoAlbum.Night, "hada", "El hada de azúcar", "Chaikovski", 1893, 17, 3.4, 8, PianoHand.Stride,
                @"G5 E5 | G5:2 F#5:2 D#5:2 E5:2 | D5 D5 D5:2 C#5 C#5 C#5:2 | C5 C5 C5:2 B4 E5 C5 E5 | B4:6 G4 E4 | G4:2 F#4:2 D#4:2 E4:2 | D4 D4 D4:2 C#4 C#4 C#4:2 | C4 C4 C4:2 B3 E4 C4 E4 | B3:6",
                @"- | Em | G A | C Em | B | Em | G A | C Em | B"),

            new PianoSong(PianoAlbum.Night, "toccata", "Toccata en re menor", "Bach", 1750, 22, 3.8, 12, PianoHand.Hold,
                @"A5,G5,A5:5 G5,F5 E5,D5 C#5:2 D5:3 | A4,G4,A4:5 E4 F4 C#4:2 D4:3 | C#4 E4 G4 A#4 C#5:2 E5:2 D5:4 | D5 E5 C#5 D5 E5 C#5 D5 E5 C#5 D5:2 E5 | F5 G5 E5 F5 G5 E5 F5 G5 E5 F5:2 G5 |
                  A5 A#5 G5 A5 A#5 G5 A5 A#5 G5 A5:3 | G5 A#5 E5 F5 A5 D5 E5 G5 C5 D5 F5 A#4 | C5 E5 A4 A#4 D5 G4 A4 C5 F4 G4 A#4 E4 | F4 A4 D4 E4 G4 C#4 D4:6",
                @"Dm Dm | Dm Dm | A D | Dm Dm | Dm Dm | Dm Dm | Gm C | Am F | Dm Dm"),

            new PianoSong(PianoAlbum.Night, "capricho", "Capricho número 24", "Paganini", 1840, 28, 4, 8, PianoHand.Stride,
                @"A4:3 A4 A4 C5 B4 A4 | E5:3 E4 E4 G#4 F#4 E4 | A4:3 A4 A4 C5 B4 A4 | E5:4 E4:4 | A5:3 A5 A5 A#5 A5 G5 | F5:3 D5 D5 F5 E5 D5 | G5:3 G5 G5 A5 G5 F5 | E5:3 C5 C5 E5 D5 C5 |
                  F5:3 B4 B4 D5 C5 B4 | E5:3 A4 A4 C5 B4 A4 | F4:3 D#5 E4 E5 D5 B4 | A4:4 A4:4",
                @"Am | E | Am | E | A | Dm | G | C | Dm G | Am | F E | Am"),

            new PianoSong(PianoAlbum.Night, "moscardon", "El vuelo del moscardón", "Rimski-Kórsakov", 1908, 32, 4.1, 4, PianoHand.March,
                @"E5,D#5 D5,C#5 D5,C#5 C5,B4 | C5,B4 A#4,A4 G#4,G4 F#4,F4 | E4,D#4 D4,C#4 D4,C#4 C4,B3 | C4,B3 A#3,A3 G#3,G3 F#3,F3 | E5,D#5 D5,C#5 C5,F5 E5,D#5 | E5,D#5 D5,C#5 C5,C#5 D5,D#5 |
                  E5,D#5 D5,C#5 C5,F5 E5,D#5 | E5,D#5 D5,C#5 C5,C#5 D5,D#5 | E5,D#5 D5,C#5 D5,C#5 C5,B4 | C5,C#5 D5,D#5 E5,F5 E5,D#5 | E5,D#5 D5,C#5 D5,C#5 C5,B4 | C5,C#5 D5,D#5 E5,F#5 G5,G#5 |
                  A5,G#5 G5,F#5 F5,A#5 A5,G#5 | A5,G#5 G5,F#5 F5,F#5 G5,G#5 | A5,G#5 G5,F#5 F5,A#5 A5,G#5 | A5,G#5 G5,F#5 F5,F#5 G5,G#5 | A5,G#5 G5,F#5 G5,F#5 F5,E5 | F5,F#5 G5,G#5 A5,A#5 A5,G#5 |
                  A5,G#5 G5,F#5 G5,F#5 F5,E5 | F5,F#5 G5,G#5 A5:2",
                @"E | - | E | - | Am | Am | Am | Am | Am | Am | Am | E | Dm | Dm | Dm | Dm | Dm | Dm | Dm E | Am")
        };

        public static readonly IReadOnlyList<PianoAlbum> Albums = All.Select(s => s.Album).Distinct().ToArray();

        public static PianoSong Find(string id) => All.FirstOrDefault(s => s.Id == id);

        public static IEnumerable<PianoSong> Of(PianoAlbum album) => All.Where(s => s.Album == album);

        public static string Name(PianoAlbum album) => album switch
        {
            PianoAlbum.Start => "Primeras notas",
            PianoAlbum.World => "Del mundo",
            PianoAlbum.Dance => "Para bailar",
            PianoAlbum.Christmas => "Navidad",
            PianoAlbum.Classics => "Los clásicos",
            PianoAlbum.Stage => "Gran orquesta",
            _ => "Noche y misterio"
        };
    }
}
