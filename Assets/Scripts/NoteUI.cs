using UnityEngine;
using UnityEngine.UI;

public class NoteUI : MonoBehaviour
{
    public static NoteUI Instance { get; private set; }

    [SerializeField] private GameObject notePanel;
    [SerializeField] private Text        titleText;
    [SerializeField] private Text        contentText;
    [SerializeField] private Button      closeButton;

    public bool IsOpen { get; private set; }

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    void Start()
    {
        notePanel.SetActive(false);
        closeButton.onClick.AddListener(CloseNote);
    }

    void Update()
    {
        if (IsOpen && Input.GetKeyDown(KeyCode.Escape)) CloseNote();
    }

    public void ShowNote(NoteData data)
    {
        titleText.text   = data.title;
        contentText.text = data.content;
        notePanel.SetActive(true);
        IsOpen = true;
        Pause(true);
    }

    public void CloseNote()
    {
        notePanel.SetActive(false);
        IsOpen = false;
        Pause(false);
    }

    static void Pause(bool on)
    {
        Time.timeScale              = on ? 0f : 1f;
        Cursor.lockState            = on ? CursorLockMode.None : CursorLockMode.Locked;
        Cursor.visible              = on;
        PlayerController.InputLocked = on;
    }
}
