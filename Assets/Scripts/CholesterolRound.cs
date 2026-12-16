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
    public RectTransform marker, warning;
    public Button startButton;
    [Header("Время в секундах")]
    public const int LevelCount = 16;
    public static int Waves(int number) => number <= 5 ? number + 1 : Mathf.Max(6, number - 4);
    public static int Seconds(int number) => 50 - 2 * Mathf.Clamp(number - 5, 0, 5);
    int roundSeconds;
    public bool developerTimer = true;
    public bool Timed { get; private set; }
    [Min(0)] public float introSeconds = 3;
    public Text[] levelDetails;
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

    void Start()
    {
        resumeButton.SetActive(false);
        menu.ConfigureLevels(this);
    }

    public void Play(int number)
    {
        if (number < 1 || number > LevelCount) return;
        if (!menu.options.developer.isOn && number > menu.options.OpenLevel) return;
        if (!menu.RequireSelection(menu.options.developer.isOn)) return;
        level = number;
        DeveloperRound = menu.options.developer.isOn;
        resumeButton.SetActive(false);
        target = Waves(level) * field.count;
        roundSeconds = Seconds(level);
        Timed = !DeveloperRound || developerTimer;
        menu.SelectPage(level);
        menu.Show(menu.game);
        string limit = Timed ? $"за {roundSeconds} с" : "без ограничения времени";
        goal.text = $"Уровень {level}\nУничтожьте все клетки {limit}\nВсего клеток — {target}";
        introLeft = introSeconds;
        intro.SetActive(true);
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
        remaining = roundSeconds;
        score = 0;
        retryAt = Time.time + 15;
        UpdateHud();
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
        if (paused && menu && menu.game.activeSelf) Pause();
    }

    void Update()
    {
        if (!menu.game.activeSelf || state == RoundState.Finished) return;
        field.TrySpawn(score % field.count);
        if (!field.Placed && !field.PreviewPlane && Time.time >= retryAt && session.subsystem != null)
        {
            session.Reset();
            retryAt = float.PositiveInfinity;
        }
        introLeft -= Time.deltaTime;
        intro.SetActive(introLeft > 0);
        if (Playing)
        {
            if (Timed) remaining -= Time.deltaTime;
            bar.Tick(Time.deltaTime);
            field.MoveCells(Time.deltaTime);
            merged |= field.pair.HasMerged;
        }
        if (remaining <= 0) Finish();
        else UpdateHud();
    }

    void UpdateHud()
    {
        int seconds = Mathf.Max(0, Mathf.CeilToInt(remaining));
        clock.text = Timed ? $"{seconds / 60:00}:{seconds % 60:00}" : "—";
        counter.text = $"{score}/{target}";
        if (CanArrange) hint.text = "Перетащите клетку по зоне или нажмите «Начать»";
        else if (Playing) hint.text = bar.Hint();
        else hint.text = ScanHint();
        startButton.gameObject.SetActive(CanArrange);
        startButton.interactable = !field.Moving;
        ShowWarning();
        hint.transform.parent.gameObject.SetActive(!intro.activeSelf && hint.text.Length > 0);
        marker.gameObject.SetActive(!intro.activeSelf && !field.Visible && field.PlacementMarker.HasValue);
        if (marker.gameObject.activeSelf)
            marker.position = Camera.main.WorldToScreenPoint(field.PlacementMarker.Value);
    }

    void ShowWarning()
    {
        Vector2 direction = Vector2.zero;
        if (Ready) direction = field.OffscreenDirection();
        warning.gameObject.SetActive(direction != Vector2.zero);
        if (direction == Vector2.zero) return;
        Vector2 limit = menu.safeArea.rect.size / 2 - new Vector2(40, 310);
        limit.y = Mathf.Max(60, limit.y);
        float scale = Mathf.Max(Mathf.Abs(direction.x) / limit.x, Mathf.Abs(direction.y) / limit.y);
        warning.anchoredPosition = direction / scale;
        if (warning.anchoredPosition.y < 0 && hint.text.Length > 0)
            warning.anchoredPosition += Vector2.up * 65;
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
        outside = false;
        if (!Playing || !field.Hit(point, item, out bool destroyed, out outside)) return false;
        if (item.broccoli) usedBroccoli = true;
        menu.sounds.Play(menu.sounds.hit);
        if (!destroyed) return true;
        score++;
        UpdateHud();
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
