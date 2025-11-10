namespace Backend.Models
{
    public enum GameEventType
    {
        // Anotaciones
        Score = 0,

        // Faltas
        Foul = 1,

        // Cambio de cuarto (1,2,3,4)
        QuarterChanged = 2,

        // Reloj: inicio / pausa
        TimerStarted = 3,
        TimerPaused = 4,

        // Fin del partido
        GameFinished = 5
    }
}
