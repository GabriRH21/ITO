using System.Linq;
using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace OrdenOnline
{
    [DisallowMultipleComponent]
    public sealed class QuestToolboxUI : MonoBehaviour
    {
        [SerializeField] private TMP_InputField questionInput, minimumInput, maximumInput;
        [SerializeField] private Button randomButton, startButton, exitButton;
        [SerializeField] private TMP_Text feedback, maximumLabel;
        private string prompt;
        private bool allowed;
        private bool hasBank;

        private void Reset() => ResolveReferences();

        private TMP_InputField InputUnder(string group) =>
            transform.Find(group)?.gameObject.GetComponentsInChildren<TMP_InputField>(true)
                .FirstOrDefault();

        private void ResolveReferences()
        {
            if (questionInput == null) questionInput = InputUnder("Question");
            if (minimumInput == null) minimumInput = InputUnder("Minimo");
            if (maximumInput == null) maximumInput = InputUnder("Maximo");
            if (randomButton == null) randomButton = transform.Find("NextQuestButton")?.GetComponent<Button>();
            if (startButton == null) startButton = transform.Find("NextQuestButton (1)")?.GetComponent<Button>();
            if (exitButton == null) exitButton = transform.Find("ExitButton")?.GetComponent<Button>();
            if (feedback == null) feedback = transform.Find("CreateText")?.GetComponent<TMP_Text>();
            if (maximumLabel == null) maximumLabel = transform.Find("Maximo/Minimum")?.GetComponent<TMP_Text>()
                ?? transform.Find("Maximo/Maximum")?.GetComponent<TMP_Text>();
        }

        internal bool Initialize(Action close, Action random, Action<RoundQuestion> submit, bool bankAvailable)
        {
            ResolveReferences();
            if (questionInput == null || minimumInput == null || maximumInput == null ||
                randomButton == null || startButton == null || exitButton == null || feedback == null)
            {
                Debug.LogError("Revisa los campos y botones de QuestToolboxUI en el prefab.", this);
                return false;
            }
            if (maximumLabel != null) maximumLabel.text = "Máximo (100)";
            prompt = feedback.text;
            feedback.richText = false;
            hasBank = bankAvailable;
            questionInput.characterLimit = HostRoom.MaxQuestion;
            minimumInput.characterLimit = maximumInput.characterLimit = HostRoom.MaxScale;
            foreach (var field in new[] { questionInput, minimumInput, maximumInput })
            {
                field.SetTextWithoutNotify("");
                field.onValueChanged.AddListener(OnEdit);
            }
            exitButton.onClick.AddListener(() => close());
            randomButton.onClick.AddListener(() => { if (allowed && hasBank) random(); });
            startButton.onClick.AddListener(() =>
            {
                if (allowed && Read(out var title, out var low, out var high))
                    submit(new RoundQuestion(title, low, high));
            });
            SetAvailable(true);
            return true;
        }

        private bool Read(out string title, out string low, out string high)
        {
            title = (questionInput.text ?? "").Replace("\r\n","\n").Replace('\r','\n').Trim();
            low = high = "";
            return title.Length <= HostRoom.MaxQuestion &&
                HostRoom.TryText(title.Replace('\n',' '),HostRoom.MaxQuestion,false,out _) &&
                HostRoom.TryText(minimumInput.text,HostRoom.MaxScale,false,out low) &&
                HostRoom.TryText(maximumInput.text,HostRoom.MaxScale,false,out high);
        }

        internal void ShowError(string message) => feedback.text = message;

        private void OnEdit(string unused)
        {
            feedback.text = prompt;
            SetAvailable(allowed);
        }

        internal void SetAvailable(bool value)
        {
            allowed = value;
            randomButton.interactable = allowed && hasBank;
            startButton.interactable = allowed && Read(out _,out _,out _);
        }
    }
}
