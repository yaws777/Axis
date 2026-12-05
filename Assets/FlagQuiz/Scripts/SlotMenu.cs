using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FlagQuiz
{
    /// <summary>
    /// Slot picker for New Game and Load Game. Load Game can also rename or delete a save.
    /// Overwriting and deleting both ask first.
    /// </summary>
    public class SlotMenu : MonoBehaviour
    {
        public TMP_Text titleText;
        public Button[] slotButtons;
        public TMP_Text[] slotLabels;
        public Button[] deleteButtons;
        public Button backButton;
        public GameObject confirmOverlay;
        public TMP_Text confirmText;
        public Button confirmYesButton;
        public TMP_Text confirmYesLabel;
        public Button confirmNoButton;
        public GameObject nameOverlay;
        public TMP_InputField nameInput;
        public Button nameStartButton;
        public Button nameCancelButton;

        private const int MaxStars = 3 * (3 * 7 + 1); // Stars x (modes x stages + globe challenge).

        private bool newGame;
        private int namingSlot;
        private Action<int, bool, string> onPicked;
        private Action onBack;
        private Action onConfirm;
        private bool wired;
        private bool renaming; // The name box edits a save instead of starting a new one.
        private Button[] renameButtons = new Button[0];

        /// <param name="picked">
        /// Receives the slot index, whether it is a new game, and the typed name (new games only).
        /// </param>
        public void Open(bool isNewGame, Action<int, bool, string> picked, Action back)
        {
            Wire();
            newGame = isNewGame;
            onPicked = picked;
            onBack = back;

            titleText.text = newGame ? "New Game - choose a slot" : "Load Game";
            Refresh();
        }

        /// <summary>
        /// Makes a Rename button left of each slot, copied from its Delete button.
        /// Built at run time, so the scene does not need to be rebuilt.
        /// </summary>
        public void CreateRenameButtons()
        {
            renameButtons = new Button[deleteButtons.Length];
            for (int i = 0; i < deleteButtons.Length; i++)
            {
                int slot = i;
                Button button = Instantiate(deleteButtons[i], deleteButtons[i].transform.parent);
                button.name = "Rename" + i;
                // Under the confirm and name boxes, like the Delete buttons.
                button.transform.SetSiblingIndex(deleteButtons[i].transform.GetSiblingIndex());

                var rect = (RectTransform)button.transform;
                rect.anchorMin = new Vector2(0.085f, rect.anchorMin.y);
                rect.anchorMax = new Vector2(0.185f, rect.anchorMax.y);
                button.GetComponentInChildren<TMP_Text>(true).text = "Rename";

                button.onClick.AddListener(() => { Click(); AskRename(slot); });
                renameButtons[i] = button;
            }
        }

        /// <summary>Esc or Back: closes an open box first, then leaves the screen.</summary>
        public void GoBack()
        {
            if (nameOverlay.activeSelf) nameOverlay.SetActive(false);
            else if (confirmOverlay.activeSelf) confirmOverlay.SetActive(false);
            else onBack?.Invoke();
        }

        private void Refresh()
        {
            confirmOverlay.SetActive(false);
            nameOverlay.SetActive(false);

            for (int i = 0; i < slotButtons.Length; i++)
            {
                bool exists = SaveSystem.Exists(i);
                slotButtons[i].interactable = newGame || exists;
                deleteButtons[i].gameObject.SetActive(!newGame && exists);
                if (i < renameButtons.Length)
                {
                    renameButtons[i].gameObject.SetActive(!newGame && exists);
                }

                string detail = exists
                    ? $"{SaveSystem.TotalStars(i)}/{MaxStars} stars   |   " +
                      $"Last played {SaveSystem.LastPlayed(i)}"
                    : "Empty";
                slotLabels[i].text = $"{Title(i)}\n<size=60%>{detail}</size>";
            }
        }

        private static string Title(int slot)
        {
            string name = SaveSystem.Name(slot);
            return name.Length > 0 ? name : $"Slot {slot + 1}";
        }

        private void Wire()
        {
            if (wired) return;
            wired = true;

            for (int i = 0; i < slotButtons.Length; i++)
            {
                int slot = i;
                slotButtons[i].onClick.AddListener(() => Choose(slot));
                deleteButtons[i].onClick.AddListener(() => AskDelete(slot));
            }

            backButton.onClick.AddListener(() => { Click(); GoBack(); });
            confirmNoButton.onClick.AddListener(() => { Click(); confirmOverlay.SetActive(false); });
            confirmYesButton.onClick.AddListener(() => { Click(); onConfirm?.Invoke(); });
            nameStartButton.onClick.AddListener(() => { Click(); ConfirmName(); });
            nameCancelButton.onClick.AddListener(() => { Click(); nameOverlay.SetActive(false); });
            nameInput.onSubmit.AddListener(_ => ConfirmName()); // Enter key.
        }

        private void Choose(int slot)
        {
            Click();
            if (!newGame) onPicked?.Invoke(slot, false, null);
            else if (SaveSystem.Exists(slot))
            {
                Ask($"Overwrite {Title(slot)}?", "Overwrite", () => AskName(slot));
            }
            else AskName(slot);
        }

        private void AskName(int slot)
        {
            renaming = false;
            ShowNameBox(slot, "Name your save", "Start", "");
        }

        private void AskRename(int slot)
        {
            renaming = true;
            ShowNameBox(slot, "Rename your save", "Save", SaveSystem.Name(slot));
        }

        private void ShowNameBox(int slot, string question, string confirm, string current)
        {
            namingSlot = slot;
            confirmOverlay.SetActive(false);
            nameOverlay.transform.Find("Question").GetComponent<TMP_Text>().text = question;
            nameStartButton.GetComponentInChildren<TMP_Text>(true).text = confirm;
            nameInput.text = current;
            nameOverlay.SetActive(true);
            nameInput.ActivateInputField(); // Ready to type.
        }

        private void ConfirmName()
        {
            if (!nameOverlay.activeSelf) return;
            nameOverlay.SetActive(false);
            // An empty name is allowed. The slot then shows its number.
            if (renaming)
            {
                SaveSystem.SetName(namingSlot, nameInput.text);
                Refresh();
            }
            else onPicked?.Invoke(namingSlot, true, nameInput.text);
        }

        private void AskDelete(int slot)
        {
            Click();
            Ask($"Delete {Title(slot)}?", "Delete", () =>
            {
                SaveSystem.Delete(slot);
                PlayerPrefs.Save();
                Refresh();
            });
        }

        private void Ask(string question, string yes, Action confirmed)
        {
            confirmText.text = $"{question}\n<size=60%>Its saved progress will be erased.</size>";
            confirmYesLabel.text = yes;
            onConfirm = confirmed;
            confirmOverlay.SetActive(true);
        }

        private static void Click()
        {
            if (AudioManager.Instance != null) AudioManager.Instance.PlayClick();
        }
    }
}
