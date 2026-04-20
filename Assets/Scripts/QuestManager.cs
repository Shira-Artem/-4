using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class QuestManager : MonoBehaviour
{
    public static QuestManager Instance { get; private set; }

    [Header("Quest Settings")]
    [SerializeField] private int  totalNotes     = 3;
    [SerializeField] private bool requireNPCTalk = true;

    [Header("UI")]
    [SerializeField] private Text       questStatusText;
    [SerializeField] private GameObject questCompletePanel;
    [SerializeField] private Button     closeQuestButton;

    [Header("World")]
    [SerializeField] private GameObject exitDoor;

    private int  notesCollected;
    private bool talkedToNPC;
    private bool done;

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    void Start()
    {
        if (questCompletePanel != null) questCompletePanel.SetActive(false);
        if (closeQuestButton   != null)
            closeQuestButton.onClick.AddListener(() => questCompletePanel.SetActive(false));
        UpdateUI();
    }

    public void NoteCollected()
    {
        if (done) return;
        notesCollected = Mathf.Min(notesCollected + 1, totalNotes);
        UpdateUI();
        Check();
    }

    public void NPCTalked()
    {
        if (done) return;
        talkedToNPC = true;
        UpdateUI();
        Check();
    }

    void Check()
    {
        if (notesCollected >= totalNotes && (!requireNPCTalk || talkedToNPC))
        {
            done = true;
            StartCoroutine(Complete());
        }
    }

    IEnumerator Complete()
    {
        if (questStatusText != null) questStatusText.text = "✅ Задание выполнено!";
        if (exitDoor != null) exitDoor.SetActive(false);

        yield return new WaitForSecondsRealtime(0.4f);

        if (questCompletePanel != null)
        {
            questCompletePanel.SetActive(true);
            Cursor.lockState             = CursorLockMode.None;
            Cursor.visible               = true;
            PlayerController.InputLocked = true;
        }
    }

    void UpdateUI()
    {
        if (questStatusText == null) return;
        string s = $"📋 Записки: {notesCollected}/{totalNotes}";
        if (requireNPCTalk) s += $"\n💬 NPC: {(talkedToNPC ? "✓" : "✗")}";
        questStatusText.text = s;
    }
}
