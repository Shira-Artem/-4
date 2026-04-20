using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class Inventory : MonoBehaviour
{
    public static Inventory Instance { get; private set; }

    [SerializeField] private GameObject inventoryPanel;
    [SerializeField] private Transform  notesContainer;
    [SerializeField] private GameObject noteButtonPrefab;
    [SerializeField] private GameObject emptyLabel;

    private readonly List<NoteData> notes = new List<NoteData>();
    private bool isOpen;

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    void Start()
    {
        inventoryPanel.SetActive(false);
        UpdateEmpty();
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.I) && !NoteUI.Instance.IsOpen)
        {
            if (isOpen) Close(); else Open();
        }
        if (isOpen && Input.GetKeyDown(KeyCode.Escape)) Close();
    }

    public void AddNote(NoteData note)
    {
        if (notes.Exists(n => n.title == note.title)) return;
        notes.Add(note);

        var btn = Instantiate(noteButtonPrefab, notesContainer);
        var t   = btn.GetComponentInChildren<Text>();
        if (t != null) t.text = note.title;

        NoteData captured = note;
        btn.GetComponent<Button>().onClick.AddListener(() => { Close(); NoteUI.Instance?.ShowNote(captured); });
        UpdateEmpty();
    }

    void Open()
    {
        isOpen = true;
        inventoryPanel.SetActive(true);
        Time.timeScale               = 0f;
        Cursor.lockState             = CursorLockMode.None;
        Cursor.visible               = true;
        PlayerController.InputLocked = true;
    }

    void Close()
    {
        isOpen = false;
        inventoryPanel.SetActive(false);
        Time.timeScale               = 1f;
        Cursor.lockState             = CursorLockMode.Locked;
        Cursor.visible               = false;
        PlayerController.InputLocked = false;
    }

    void UpdateEmpty()
    {
        if (emptyLabel != null) emptyLabel.SetActive(notes.Count == 0);
    }
}
