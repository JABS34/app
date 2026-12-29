using Berneox.Survival;
using UnityEngine;

/// <summary>Watches which movements the player already uses, and tells the others when they would be of use.</summary>
public sealed class SurvivorLessons : MonoBehaviour
{
    private const float LookInterval = 0.5f, ZipNear = 7f;

    private SurvivalSession session;
    private MoveLessons lessons;
    private float nextLook;

    private void Awake()
    {
        session = SurvivalSession.Current;
        lessons = new MoveLessons(BerneoxPreferences.KnownMoves);
        PrototypePlayerController movement = session.Movement;
        movement.Jumped += OnJumped;
        movement.Vaulted += OnVaulted;
        movement.Slid += OnSlid;
        movement.RideStarted += OnRode;
        session.Combat.Attacked += OnAttacked;
    }

    private void OnDestroy()
    {
        if (session == null) return;
        if (session.Movement != null)
        {
            session.Movement.Jumped -= OnJumped;
            session.Movement.Vaulted -= OnVaulted;
            session.Movement.Slid -= OnSlid;
            session.Movement.RideStarted -= OnRode;
        }
        if (session.Combat != null) session.Combat.Attacked -= OnAttacked;
    }

    private void OnJumped() => Learn(MoveLesson.Jump);
    private void OnVaulted() => Learn(MoveLesson.Vault);
    private void OnSlid() => Learn(MoveLesson.Slide);
    private void OnRode() => Learn(MoveLesson.Zip);

    private void OnAttacked()
    {
        if (session.Combat.Style == BlowStyle.Drop) Learn(MoveLesson.Drop);
    }

    private void Learn(MoveLesson lesson)
    {
        if (lessons.Learn(lesson)) BerneoxPreferences.KnownMoves = lessons.Known;
    }

    private void Update()
    {
        if (Time.timeScale <= 0f || Time.time < nextLook) return;
        nextLook = Time.time + LookInterval;
        bool calm = !session.Horde.HordeActive && session.Horde.ActiveZombies.Count == 0 && session.Player.IsAlive && !session.Movement.IsBusy;
        if (!calm || !session.IsQuiet) return;
        int known = lessons.Known;
        Vector3 place = transform.position;
        string text = lessons.Next(session.ElapsedSeconds, true, !lessons.Knows(MoveLesson.Vault) && session.Movement.IsByLow, session.Movement.IsSprinting,
            ZipRoute.DistanceToNearest(place.x, place.z) < ZipNear);
        if (known != lessons.Known) BerneoxPreferences.KnownMoves = lessons.Known;
        if (text != null) session.ShowMessage(text);
    }
}
