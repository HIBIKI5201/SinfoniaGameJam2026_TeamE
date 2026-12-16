using UnityEngine;

/// <summary>
/// モード（難易度）ごとのバランス設定データ。
/// </summary>
[CreateAssetMenu(fileName = "DifficultyConfig", menuName = "Game/Data/DifficultyConfig")]
public class DifficultyConfig : ScriptableObject
{
    [Header("基本情報")]
    [Tooltip("この設定が対応するゲームモード")]
    [SerializeField] private GameMode _gameMode = GameMode.Easy;

    [Tooltip("UI に表示するモード名")]
    [SerializeField] private string _displayName = "Easy";

    [Header("進行・速度")]
    [Tooltip("制限時間（秒）。0以下なら制限時間なし")]
    [Min(0f)]
    [SerializeField] private float _timeLimit = 60f;

    [Tooltip("基本スクロール速度")]
    [Min(0f)]
    [SerializeField] private float _baseScrollSpeed = 10f;

    [Header("出現設定")]
    [Tooltip("このモードで使用するプレゼントの色一覧")]
    [SerializeField] private PresentColor[] _availableColors = { PresentColor.Red };

    [Tooltip("家を生成する間隔（秒）")]
    [Min(0.1f)]
    [SerializeField] private float _houseSpawnInterval = 1.5f;

    [Tooltip("悪い子の家（電気ON）の出現率（0〜1）")]
    [Range(0f, 1f)]
    [SerializeField] private float _awakeHouseRate = 0.3f;

    [Header("ルール")]
    [Tooltip("フィーバーシステムを有効にするか")]
    [SerializeField] private bool _isFeverEnabled = true;

    [Tooltip("1ミスで即ゲームオーバーにするか（エンドレス用）")]
    [SerializeField] private bool _isMissInstantGameOver = false;

    /// <summary>対応するゲームモード。</summary>
    public GameMode GameMode => _gameMode;

    /// <summary>UI 表示用のモード名。</summary>
    public string DisplayName => _displayName;

    /// <summary>制限時間（秒）。0 以下なら無制限。</summary>
    public float TimeLimit => _timeLimit;

    /// <summary>基本スクロール速度。</summary>
    public float BaseScrollSpeed => _baseScrollSpeed;

    /// <summary>このモードで使用可能なプレゼント色の配列。</summary>
    public PresentColor[] AvailableColors => _availableColors;

    /// <summary>家を生成する間隔（秒）。</summary>
    public float HouseSpawnInterval => _houseSpawnInterval;

    /// <summary>電気 ON（悪い子）の家の出現率（0〜1）。</summary>
    public float AwakeHouseRate => _awakeHouseRate;

    /// <summary>フィーバーシステムが有効かどうか。</summary>
    public bool IsFeverEnabled => _isFeverEnabled;

    /// <summary>1ミスで即終了するモードかどうか。</summary>
    public bool IsMissInstantGameOver => _isMissInstantGameOver;
}
