using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

public class CholesterolRound : MonoBehaviour
{
    public ARSession session;
    public MoleculeField field;
    public GameMenu menu;
    public ExercisePanel exercise;
    public VegetableBar bar;
    public GameObject intro, resumeButton, vegetables;
    public Text goal, clock, counter, hint;
    public GameObject hintPanel;
    public RectTransform marker, warning;
    public Button startButton;
    public const int LevelCount = 16;
    public static int Waves(int number) => number <= 5 ? number + 1 : Mathf.Max(6, number - 4);
    public static int Seconds(int number) => 50 - 2 * Mathf.Clamp(number - 5, 0, 5);
    int displayedSeconds;
    public bool developerTimer = true;
    public bool Timed { get; private set; }
    [Min(0)] public float introSeconds = 3;
    int level, score, target;
    float remaining, introLeft, retryAt;
    enum RoundState { Preparing, Playing, Finished }
    RoundState state = RoundState.Finished;
    bool Ready => menu.game.activeSelf && !intro.activeSelf && field.Visible &&
                  ARSession.state == ARSessionState.SessionTracking;
    public bool CanArrange => state == RoundState.Preparing && Ready;
    public bool DeveloperRound { get; private set; }
    bool merged, usedBroccoli, broccoliAvailable;
    public int RecordBadges(CampaignRewards rewards) =>
        rewards.Record(score == target, merged, broccoliAvailable, usedBroccoli, remaining);
    public bool Playing => state == RoundState.Playing && Ready;

    public void Play(int number)
    {
        if (number < 1 || number > LevelCount) return;
        bool developer = menu.options.developer.isOn;
        if (!developer && number > menu.options.OpenLevel) return;
        if (!menu.RequireSelection(developer)) return;
        level = number;
        DeveloperRound = developer;
        resumeButton.SetActive(false);
        target = Waves(level) * field.count;
        Timed = !DeveloperRound || developerTimer;
        menu.SelectPage(level);
        menu.Show(menu.game);
        string limit = Timed ? $"за {Seconds(level)} с" : "без ограничения времени";
        goal.text = $"Уровень {level}\nУничтожьте все клетки {limit}\nВсего клеток - {target}";
        introLeft = introSeconds;
        intro.SetActive(introLeft > 0);
        ResetField();
    }

    void ResetField()
    {
        field.Clear();
        state = RoundState.Preparing;
        merged = usedBroccoli = false;
        broccoliAvailable = menu.options.OpenLevel > 10;
        field.pair.Reset();
        field.pair.Configure(level);
        vegetables.SetActive(false);
        bar.ResetBar(menu.options);
        remaining = Seconds(level);
        UpdateClock((int)remaining);
        score = 0;
        counter.text = $"0/{target}";
        retryAt = Time.time + 15;
        UpdateHud(false, Vector2.zero);
    }

    public void Begin()
    {
        if (!CanArrange || field.Moving || !field.CheckSpace()) return;
        state = RoundState.Playing;
        startButton.gameObject.SetActive(false);
        vegetables.SetActive(true);
    }

    public void Scan()
    {
        if (!field.Placed && session.subsystem != null) session.Reset();
        ResetField();
    }

    public void Pause()
    {
        field.StopMoving();
        resumeButton.SetActive(true);
        menu.Show(menu.home);
    }

    public void Resume()
    {
        if (!menu.RequireSelection(DeveloperRound)) return;
        resumeButton.SetActive(false);
        menu.Show(menu.game);
        retryAt = Time.time + 15;
    }

    void OnApplicationPause(bool paused)
    {
        if (paused && menu.game.activeSelf) Pause();
    }

    void Update()
    {
        if (!menu.game.activeSelf || state == RoundState.Finished) return;
        if (!field.Placed) field.TrySpawn(score % field.count);
        if (!field.Placed && !field.PreviewPlane && Time.time >= retryAt && session.subsystem != null)
        {
            session.Reset();
            retryAt = float.PositiveInfinity;
        }
        if (intro.activeSelf)
        {
            introLeft -= Time.deltaTime;
            if (introLeft > 0) return;
            intro.SetActive(false);
        }

        bool ready = Ready;
        bool playing = ready && state == RoundState.Playing;
        Vector2 direction = ready ? field.UpdateCells(Time.deltaTime, playing) : Vector2.zero;
        if (playing)
        {
            merged |= field.pair.HasMerged;
            bar.Tick(Time.deltaTime);
            if (Timed) remaining -= Time.deltaTime;
            if (remaining <= 0) { Finish(); return; }
            if (remaining <= displayedSeconds - 1) UpdateClock(Mathf.CeilToInt(remaining));
        }
        UpdateHud(ready, direction);
    }

    void UpdateClock(int seconds)
    {
        displayedSeconds = seconds;
        clock.text = Timed ? $"{seconds / 60:00}:{seconds % 60:00}" : "-";
    }

    static void SetVisible(GameObject item, bool visible)
    {
        if (item.activeSelf != visible) item.SetActive(visible);
    }

    void UpdateHud(bool ready, Vector2 direction)
    {
        bool arrange = ready && state == RoundState.Preparing;
        string message = !ready ? ScanHint() : arrange
            ? "Перетащите клетку по зоне или нажмите \"Начать\"" : bar.Hint();
        if (hint.text != message) hint.text = message;
        SetVisible(startButton.gameObject, arrange);
        if (arrange) startButton.interactable = !field.Moving;
        ShowWarning(direction);
        SetVisible(hintPanel, !intro.activeSelf && message.Length > 0);
        bool showMarker = !intro.activeSelf && !field.Visible && field.PlacementMarker.HasValue;
        SetVisible(marker.gameObject, showMarker);
        if (showMarker) marker.position = field.arCamera.WorldToScreenPoint(field.PlacementMarker.Value);
    }

    void ShowWarning(Vector2 direction)
    {
        SetVisible(warning.gameObject, direction != Vector2.zero);
        if (direction == Vector2.zero) return;
        Vector2 limit = menu.safeArea.rect.size / 2 - new Vector2(40, 310);
        limit.y = Mathf.Max(60, limit.y);
        float scale = Mathf.Max(Mathf.Abs(direction.x) / limit.x, Mathf.Abs(direction.y) / limit.y);
        Vector2 position = direction / scale;
        if (position.y < 0 && hint.text.Length > 0) position.y += 65;
        warning.anchoredPosition = position;
    }

    string ScanHint()
    {
        if (ARSession.state == ARSessionState.Unsupported) return "AR недоступна на этом устройстве";
        if (field.AnchorShifted) return "Уточняем привязку. Держите участок в кадре";
        if (ARSession.state == ARSessionState.SessionTracking)
            return field.Placed ? "Покажите больше поверхности" : field.ScanStatus;
        return ARSession.notTrackingReason switch
        {
            NotTrackingReason.InsufficientLight => "Добавьте света",
            NotTrackingReason.InsufficientFeatures => "Наведите камеру на узор или край ковра",
            NotTrackingReason.ExcessiveMotion => "Ведите телефон медленнее",
            NotTrackingReason.CameraUnavailable => "Проверьте доступ к камере",
            _ => "Направьте камеру на пол или стол"
        };
    }

    public bool Attack(Vector2 point, Vegetable item, out bool outside)
    {
        if (!field.Hit(point, item, out bool destroyed, out outside)) return false;
        if (item.broccoli) usedBroccoli = true;
        menu.sounds.Play(menu.sounds.hit);
        if (!destroyed) return true;
        score++;
        counter.text = $"{score}/{target}";
        if (score == target) Finish();
        else if (score % field.count == 0) field.NextWave();
        return true;
    }

    void Finish()
    {
        state = RoundState.Finished;
        field.Clear();
        exercise.Show(level, score, target);
    }
}
