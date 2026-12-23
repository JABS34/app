using System.Collections.Generic;
using System.Linq;

namespace Berneox.Piano
{
    /// <summary>
    /// The repertoire, from the easiest to the hardest. Every piece is in the public domain: the last of
    /// their authors died in 1907. These arrangements were written for BERNEOX. See docs/juegos/PIANO.md.
    /// </summary>
    public static class PianoSongs
    {
        public static readonly IReadOnlyList<PianoSong> All = new[]
        {
            new PianoSong("alegria", "Himno a la alegría", "Beethoven", 0, 2.5, 4, PianoHand.March,
                @"F#4 F#4 G4 A4 | A4 G4 F#4 E4 | D4 D4 E4 F#4 | F#4*3,E4:2 E4:2 |
                  F#4 F#4 G4 A4 | A4 G4 F#4 E4 | D4 D4 E4 F#4 | E4*3,D4:2 D4:2 |
                  E4 E4 F#4 D4 | E4 F#4,G4 F#4 D4 | E4 F#4,G4 F#4 E4 | D4 E4 A3:2 |
                  F#4 F#4 G4 A4 | A4 G4 F#4 E4 | D4 D4 E4 F#4 | E4*3,D4:2 D4:2",
                @"D | A | D | D A | D | A | D | A D | A D | A D | A D | E A | D | A | D | A D"),

            new PianoSong("elisa", "Para Elisa", "Beethoven", 0, 3.3, 6, PianoHand.Rise,
                @"E5 D#5 | E5 D#5 E5 B4 D5 C5 | A4:3 C4 E4 A4 | B4:3 E4 G#4 B4 | C5:3 E4 E5 D#5 |
                  E5 D#5 E5 B4 D5 C5 | A4:3 C4 E4 A4 | B4:3 E4 C5 B4 | A4:3 B4 C5 D5 |
                  E5:3 G4 F5 E5 | D5:3 F4 E5 D5 | C5:3 E4 D5 C5 | B4:3 E4 E5 D#5 |
                  E5 D#5 E5 B4 D5 C5 | A4:3 C4 E4 A4 | B4:3 E4 C5 B4 | A4:4",
                @"- | - | Am | E | Am | - | Am | E | Am | C | G | Am | E | - | Am | E | Am"),

            new PianoSong("cascabeles", "Cascabeles", "Pierpont", 0, 2.7, 4, PianoHand.March,
                @"B4 B4 B4:2 | B4 B4 B4:2 | B4 D5 G4*3,A4:2 | B4:4 |
                  C5 C5 C5*3,C5:2 | C5 B4 B4 B4,B4 | B4 A4 A4 B4 | A4:2 D5:2 |
                  B4 B4 B4:2 | B4 B4 B4:2 | B4 D5 G4*3,A4:2 | B4:4 |
                  C5 C5 C5*3,C5:2 | C5 B4 B4 B4,B4 | D5 D5 C5 A4 | G4:4",
                @"G | G | G | G | C | G | A | D | G | G | G | G | C | G | D | G"),

            new PianoSong("minueto", "Minueto en sol", "Petzold", 2, 3.2, 6, PianoHand.Broken,
                @"D5:2 G4 A4 B4 C5 | D5:2 G4:2 G4:2 | E5:2 C5 D5 E5 F#5 | G5:2 G4:2 G4:2 |
                  C5:2 D5 C5 B4 A4 | B4:2 C5 B4 A4 G4 | F#4:2 G4 A4 B4 G4 | A4:6 |
                  D5:2 G4 A4 B4 C5 | D5:2 G4:2 G4:2 | E5:2 C5 D5 E5 F#5 | G5:2 G4:2 G4:2 |
                  C5:2 D5 C5 B4 A4 | B4:2 C5 B4 A4 G4 | A4:2 B4 A4 G4 F#4 | G4:6",
                @"G | G | C | G | Am | G | D | D | G | G | C | G | Am | G | D | G"),

            new PianoSong("greensleeves", "Greensleeves", "Tradicional inglesa", 4, 3.1, 6, PianoHand.Rise,
                @"A4 | C5:2 D5 E5*3,F5:2 E5 | D5:2 B4 G4*3,A4:2 B4 | C5:2 A4 A4*3,G#4:2 A4 | B4:2 G#4 E4:2 A4 |
                  C5:2 D5 E5*3,F5:2 E5 | D5:2 B4 G4*3,A4:2 B4 | C5*3,B4:2 A4 G#4*3,F#4:2 G#4 | A4:3 A4:3 |
                  G5:3 G5*3,F#5:2 E5 | D5:2 B4 G4*3,A4:2 B4 | C5:2 A4 A4*3,G#4:2 A4 | B4:2 G#4 E4:3 |
                  G5:3 G5*3,F#5:2 E5 | D5:2 B4 G4*3,A4:2 B4 | C5*3,B4:2 A4 G#4*3,F#4:2 G#4 | A4:5",
                @"- | Am | G | Am | E | Am | G | Am E | Am | C | G | Am | E | C | G | Am E | Am"),

            new PianoSong("gruta", "En la gruta del rey de la montaña", "Grieg", 6, 3.3, 8, PianoHand.March,
                @"B3 C#4 D4 E4 F#4 D4 F#4:2 | F4 C#4 F4:2 E4 C4 E4:2 | B3 C#4 D4 E4 F#4 D4 F#4 B4 | A4 F#4 D4 F#4 A4:4 |
                  F#4 G#4 A#4 B4 C#5 A#4 C#5:2 | D5 A#4 D5:2 C#5 A#4 C#5:2 | F#4 G#4 A#4 B4 C#5 A#4 C#5:2 | D5 A#4 D5:2 C#5:4 |
                  B4 C#5 D5 E5 F#5 D5 F#5:2 | F5 C#5 F5:2 E5 C5 E5:2 | B4 C#5 D5 E5 F#5 D5 F#5 B5 | A5 F#5 D5 F#5 B5:4",
                @"Bm | C# C | Bm | D | F# | F# | F# | F# | Bm | C# C | Bm | D Bm"),

            new PianoSong("cisnes", "El lago de los cisnes", "Chaikovski", 9, 3.1, 8, PianoHand.Broken,
                @"F#5:4 B4 C#5 D5 E5 | F#5:3 D5 F#5:3 D5 | F#5:3 B4 D5 B4 G4 D5 | B4:5 E5 D5 C#5 |
                  F#5:4 B4 C#5 D5 E5 | F#5:3 D5 F#5:3 D5 | F#5:3 B4 D5 B4 G4 D5 | B4:4 B4 C#5 D5 E5",
                @"Bm | D | Bm G | Bm F# | Bm | D | Bm G | Bm"),

            new PianoSong("preludio", "Preludio en do", "Bach", 12, 3.6, 8, PianoHand.Hold,
                @"C4 E4 G4 C5 E5 G4 C5 E5 | C4 D4 A4 D5 F5 A4 D5 F5 | B3 D4 G4 D5 F5 G4 D5 F5 | C4 E4 G4 C5 E5 G4 C5 E5 |
                  C4 E4 A4 E5 A5 A4 E5 A5 | C4 D4 F#4 A4 D5 F#4 A4 D5 | B3 D4 G4 D5 G5 G4 D5 G5 | B3 C4 E4 G4 C5 E4 G4 C5 |
                  A3 C4 E4 G4 C5 E4 G4 C5 | D4 A4 D5 F#5 C6 D5 F#5 C6 | G4 B4 D5 G5 B5 D5 G5 B5 | B3 D4 G4 D5 F5 G4 D5 F5",
                @"C | Dm | G | C | Am | D | G | C | Am | D | G | G"),

            new PianoSong("primavera", "La primavera", "Vivaldi", 15, 3.5, 8, PianoHand.March,
                @"E5 | G#5 G#5 G#5 F#5,E5 B5:3 B5,A5 | G#5 G#5 G#5 F#5,E5 B5:3 B5,A5 | G#5 A5,B5 A5 G#5 F#5 D#5 B4 E5 |
                  G#5 G#5 G#5 F#5,E5 B5:3 B5,A5 | G#5 G#5 G#5 F#5,E5 B5:3 B5,A5 | G#5 A5,B5 A5 G#5 F#5:3 E5 |
                  B5 A5,G#5 A5 B5 C#6 B5:2 E5 | B5 A5,G#5 A5 B5 C#6 B5:2 E5 | C#6 B5 A5 G#5 F#5*3,E5:2 F#5:2 | E5:3 B4 E5:3",
                @"- | E | E | E B | E | E | E B | E A | E A | A B | E"),

            new PianoSong("cancan", "Can-can", "Offenbach", 18, 3.6, 4, PianoHand.March,
                @"C5:4 | D5 F5 E5 D5 | G5:2 G5:2 | G5 A5 E5 F5 | D5:2 D5:2 | D5 F5 E5 D5 | C5 C6 B5 A5 | G5 F5 E5 D5 |
                  C5:4 | D5 F5 E5 D5 | G5:2 G5:2 | G5 A5 E5 F5 | D5:2 D5:2 | D5 F5 E5 D5 | C5 G5 D5 E5 | C5:2 G5:2",
                @"C | G | C | C G | G | G | C | G | C | G | C | C G | G | G | C G | C"),

            new PianoSong("canon", "Canon en re", "Pachelbel", 21, 3.8, 8, PianoHand.Broken,
                @"F#5:4 E5:4 | D5:4 C#5:4 | B4:4 A4:4 | B4:4 C#5:4 |
                  D4:2 F#4:2 A4:2 G4:2 | F#4:2 D4:2 F#4:2 E4:2 | D4:2 B3:2 D4:2 A4:2 | G4:2 B4:2 A4:2 G4:2 |
                  A5 F#5,G5 A5 F#5,G5 A5,A4 B4,C#5 D5,E5 F#5,G5 | F#5 D5,E5 F#5 F#4,G4 A4,B4 A4,G4 A4,F#4 G4,A4 |
                  G4 B4,A4 G4 F#4,E4 F#4,E4 D4,E4 F#4,G4 A4,B4 | G4 B4,A4 B4 C#5,D5 A4,B4 C#5,D5 E5,F#5 G5,A5",
                @"D A | Bm F#m | G D | G A | D A | Bm F#m | G D | G A | D A | Bm F#m | G D | G A"),

            new PianoSong("turca", "Marcha turca", "Mozart", 24, 4.1, 8, PianoHand.March,
                @"B4 A4 G#4 A4 | C5:4 D5 C5 B4 C5 | E5:4 F5 E5 D#5 E5 | B5 A5 G#5 A5 B5 A5 G#5 A5 | C6:4 A5:2 C6:2 |
                  B5:2 A5:2 G5:2 A5:2 | B5:2 A5:2 G5:2 A5:2 | B5:2 A5:2 G5:2 F#5:2 | E5:4 E5:2 F5:2 |
                  G5:2 G5:2 A5 G5 F5 E5 | D5:4 E5:2 F5:2 | G5:2 G5:2 A5 G5 F5 E5 | D5:4 C5:2 D5:2 |
                  E5:2 E5:2 F5 E5 D5 C5 | B4:4 C5:2 D5:2 | E5:2 E5:2 F5 E5 D5 C5 | B4:4",
                @"- | Am | Am | Am | Am | Em | Em | Em B | Em C | C | G | C | G | Am | E | Am | E")
        };

        public static PianoSong Find(string id) => All.FirstOrDefault(s => s.Id == id);
    }
}
