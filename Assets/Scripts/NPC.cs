using UnityEngine;
using UnityEngine.UI;

public class NPC : MonoBehaviour
{
    [Header("Dialogue")]
    [SerializeField] private string npcName = "Незнакомец";
    [SerializeField, TextArea(2,5)] private string[] dialogueLines =
    {
        "Добро пожаловать, путник. Давно здесь никого не видел.",
        "В этом месте спрятаны три записки. Найди их все — и выход откроется.",
        "Удачи. Ты ещё вернёшься... надеюсь."
    };

    [Header("UI")]
    [SerializeField] private GameObject dialoguePanel;
    [SerializeField] private Text       npcNameText;
    [SerializeField] private Text       dialogueText;
    [SerializeField] private Button     nextButton;
    [SerializeField] private Button     closeButton;
    [SerializeField] private Text       nextButtonLabel;

    private bool playerNear;
    private bool isOpen;
    private bool alreadyTalked;
    private int  lineIndex;

    void Start()
    {
        dialoguePanel.SetActive(false);
        nextButton.onClick.AddListener(NextLine);
        closeButton.onClick.AddListener(CloseDialogue);
    }

    void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player")) playerNear = true;
    }

    void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Player")) { playerNear = false; if (isOpen) CloseDialogue(); }
    }

    void Update()
    {
        if (playerNear && !isOpen && Input.GetKeyDown(KeyCode.E)) OpenDialogue();
    }

    void OpenDialogue()
    {
        lineIndex = 0;
        isOpen    = true;
        npcNameText.text = npcName;
        dialoguePanel.SetActive(true);
        ShowLine();

        Time.timeScale               = 0f;
        Cursor.lockState             = CursorLockMode.None;
        Cursor.visible               = true;
        PlayerController.InputLocked = true;

        if (!alreadyTalked) { alreadyTalked = true; QuestManager.Instance?.NPCTalked(); }
    }

    void ShowLine()
    {
        dialogueText.text = dialogueLines[lineIndex];
        bool last = lineIndex >= dialogueLines.Length - 1;
        if (nextButtonLabel != null) nextButtonLabel.text = last ? "Завершить" : "Далее ▶";
    }

    void NextLine()
    {
        lineIndex++;
        if (lineIndex >= dialogueLines.Length) CloseDialogue();
        else ShowLine();
    }

    void CloseDialogue()
    {
        isOpen = false;
        dialoguePanel.SetActive(false);
        Time.timeScale               = 1f;
        Cursor.lockState             = CursorLockMode.Locked;
        Cursor.visible               = false;
        PlayerController.InputLocked = false;
    }
}
