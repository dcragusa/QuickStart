using System;
using System.Collections;
using System.Collections.Generic;
using BBI.Unity.Game;
using Doozy.Engine.UI;
using Doozy.Engine.UI.Input;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace QuickStart
{
    public class QuickStartModalUI : MonoBehaviour
    {
        private static readonly AccessTools.FieldRef<FrontEndProfileUIController, TextMeshProUGUI> sVersionTextRef =
            SafeFieldRef<FrontEndProfileUIController, TextMeshProUGUI>("m_VersionText");

        private static readonly AccessTools.FieldRef<FrontEndProfileUIController, UIView> sProfileSelectionViewRef =
            SafeFieldRef<FrontEndProfileUIController, UIView>("m_ProfileSelectionUIView");

        private static QuickStartModalUI sInstance;

        private static readonly Color ColBackdrop = new Color(0.02f, 0.04f, 0.07f, 0.84f);
        private static readonly Color ColPanelBorder = new Color(0.89f, 0.75f, 0.22f, 0.98f);
        private static readonly Color ColPanelFill = new Color(0.06f, 0.09f, 0.14f, 0.98f);
        private static readonly Color ColHeaderBg = new Color(0.10f, 0.15f, 0.23f, 1.0f);
        private static readonly Color ColLabelText = new Color(0.76f, 0.83f, 0.91f, 1.0f);
        private static readonly Color ColMutedText = new Color(0.55f, 0.63f, 0.73f, 1.0f);
        private static readonly Color ColOptionIdleBg = new Color(0.09f, 0.13f, 0.20f, 0.96f);
        private static readonly Color ColOptionIdleBorder = new Color(0.32f, 0.42f, 0.54f, 0.90f);
        private static readonly Color ColOptionSelBg = new Color(0.24f, 0.21f, 0.09f, 0.98f);
        private static readonly Color ColOptionSelBorder = new Color(0.89f, 0.75f, 0.22f, 1.0f);
        private static readonly Color ColInputBg = new Color(0.04f, 0.06f, 0.10f, 1.0f);
        private static readonly Color ColLaunchBg = new Color(0.89f, 0.75f, 0.22f, 1.0f);
        private static readonly Color ColLaunchDisabledBg = new Color(0.22f, 0.25f, 0.30f, 0.90f);
        private static readonly Color ColLaunchText = new Color(0.05f, 0.07f, 0.11f, 1.0f);
        private static readonly Color ColLaunchDisabledText = new Color(0.52f, 0.56f, 0.62f, 1.0f);
        private static readonly Color ColErrorText = new Color(0.98f, 0.36f, 0.28f, 1.0f);

        private FrontEndProfileUIController _controller;
        private DifficultyModeAsset _difficulty;
        private CanvasGroup _profileViewCanvasGroup;
        private TMP_FontAsset _font;

        private bool _isOpen;
        private bool _isSubmitting;
        private bool _invertYAxis;
        private int _voiceIndex;
        private bool _ignoreOxygenDrain;
        private bool _showOxygenDrainToggle;

        private TMP_InputField _nameInput;
        private TextMeshProUGUI _statusText;
        private Button _launchButton;
        private Image _launchBorder;
        private Image _launchFill;
        private TextMeshProUGUI _launchText;

        private OptionButtonVisual _orientationStandardBtn;
        private OptionButtonVisual _orientationInvertedBtn;
        private readonly List<OptionButtonVisual> _voiceButtons = new List<OptionButtonVisual>();
        private OptionButtonVisual _o2EnabledBtn;
        private OptionButtonVisual _o2DisabledBtn;

        private sealed class OptionButtonVisual
        {
            public Button Button;
            public Image Border;
            public Image Fill;
            public TextMeshProUGUI Label;
        }

        public static bool IsModalOpen => sInstance != null && sInstance._isOpen;

        public static void Open(
            FrontEndProfileUIController controller,
            DifficultyModeAsset difficulty,
            bool initialIgnoreOxygenDrain,
            bool showOxygenDrainToggle)
        {
            if (controller == null || difficulty == null)
            {
                return;
            }

            if (sInstance != null)
            {
                Close();
            }

            var rootGo = new GameObject("LYNX_QuickStartModal");
            DontDestroyOnLoad(rootGo);
            sInstance = rootGo.AddComponent<QuickStartModalUI>();
            sInstance.Initialize(controller, difficulty, initialIgnoreOxygenDrain, showOxygenDrainToggle);
        }

        public static void Close()
        {
            if (sInstance == null)
            {
                return;
            }

            var inst = sInstance;
            sInstance = null;
            inst.CleanupAndDestroy();
        }

        private void Initialize(
            FrontEndProfileUIController controller,
            DifficultyModeAsset difficulty,
            bool initialIgnoreOxygenDrain,
            bool showOxygenDrainToggle)
        {
            _controller = controller;
            _difficulty = difficulty;
            _invertYAxis = Plugin.ConfigSettings != null
                ? Plugin.ConfigSettings.InvertYAxis.Value
                : LynxControlsUserOptions.InvertYAxis;
            _ignoreOxygenDrain = initialIgnoreOxygenDrain && showOxygenDrainToggle;
            _showOxygenDrainToggle = showOxygenDrainToggle;

            int voiceCount = QuickStartFlow.GetVoiceCount();
            int savedVoice = Plugin.ConfigSettings != null ? Plugin.ConfigSettings.VoiceIndex.Value : 0;
            _voiceIndex = Mathf.Clamp(savedVoice, 0, voiceCount - 1);

            _font = ResolveFont(controller);
            AcquireLocks(controller);
            BuildUI(voiceCount);

            _isOpen = true;
            Cursor.visible = true;
            Cursor.lockState = CursorLockMode.None;

            string prefill = Plugin.ConfigSettings != null ? Plugin.ConfigSettings.DefaultSaveName.Value : string.Empty;
            if (!string.IsNullOrEmpty(prefill))
            {
                _nameInput.text = QuickStartFlow.SanitizeProfileName(prefill);
            }

            RefreshSelectionVisuals();
            ValidateAndUpdateLaunchState();
            StartCoroutine(FocusInputNextFrame());
        }

        private IEnumerator FocusInputNextFrame()
        {
            yield return null;
            if (!_isOpen || _nameInput == null)
            {
                yield break;
            }

            _nameInput.Select();
            _nameInput.ActivateInputField();
        }

        private void Update()
        {
            if (!_isOpen)
            {
                return;
            }

            if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (!_isSubmitting)
                {
                    Close();
                }
                return;
            }

            if ((Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)) &&
                !_isSubmitting &&
                _launchButton != null &&
                _launchButton.interactable)
            {
                OnLaunchClicked();
            }
        }

        private void OnDestroy()
        {
            if (sInstance == this)
            {
                sInstance = null;
                ReleaseLocks();
            }
        }

        private void AcquireLocks(FrontEndProfileUIController controller)
        {
            if (controller != null)
            {
                ((ILockedByPopup)controller).TogglePopupLock(true);

                if (sProfileSelectionViewRef != null)
                {
                    var view = sProfileSelectionViewRef(controller);
                    if (view != null)
                    {
                        _profileViewCanvasGroup = view.GetComponent<CanvasGroup>();
                        if (_profileViewCanvasGroup != null)
                        {
                            _profileViewCanvasGroup.interactable = false;
                            _profileViewCanvasGroup.blocksRaycasts = false;
                        }
                    }
                }
            }

            BackButton.Disable();
        }

        private void ReleaseLocks()
        {
            _isOpen = false;

            if (_profileViewCanvasGroup != null)
            {
                _profileViewCanvasGroup.interactable = true;
                _profileViewCanvasGroup.blocksRaycasts = true;
                _profileViewCanvasGroup = null;
            }

            if (_controller != null)
            {
                ((ILockedByPopup)_controller).TogglePopupLock(false);

                if (EventSystem.current != null && _controller.CurrentlySelectedProfileButton != null)
                {
                    EventSystem.current.SetSelectedGameObject(_controller.CurrentlySelectedProfileButton.gameObject);
                }
            }

            BackButton.Enable();
        }

        private void CleanupAndDestroy()
        {
            ReleaseLocks();
            Destroy(gameObject);
        }

        private void BuildUI(int voiceCount)
        {
            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 5000;

            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            gameObject.AddComponent<GraphicRaycaster>();

            // Fullscreen raycast-blocking backdrop
            var backdropGo = CreateUIObject("Backdrop", transform);
            StretchFull(backdropGo.GetComponent<RectTransform>());
            var backdropImg = backdropGo.AddComponent<Image>();
            backdropImg.color = ColBackdrop;
            backdropImg.raycastTarget = true;

            // Modal outer frame (gold border)
            var panelBorderGo = CreateUIObject("PanelBorder", backdropGo.transform);
            var panelBorderRect = panelBorderGo.GetComponent<RectTransform>();
            panelBorderRect.anchorMin = new Vector2(0.5f, 0.5f);
            panelBorderRect.anchorMax = new Vector2(0.5f, 0.5f);
            panelBorderRect.pivot = new Vector2(0.5f, 0.5f);
            panelBorderRect.sizeDelta = new Vector2(640f, 0f);
            panelBorderGo.AddComponent<Image>().color = ColPanelBorder;

            var borderLayout = panelBorderGo.AddComponent<VerticalLayoutGroup>();
            borderLayout.padding = new RectOffset(2, 2, 2, 2);
            borderLayout.childControlWidth = true;
            borderLayout.childControlHeight = true;
            borderLayout.childForceExpandWidth = true;
            borderLayout.childForceExpandHeight = false;

            var borderFitter = panelBorderGo.AddComponent<ContentSizeFitter>();
            borderFitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            borderFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            // Modal inner fill
            var panelFillGo = CreateUIObject("PanelFill", panelBorderGo.transform);
            panelFillGo.AddComponent<Image>().color = ColPanelFill;

            var panelLayout = panelFillGo.AddComponent<VerticalLayoutGroup>();
            panelLayout.padding = new RectOffset(24, 24, 20, 22);
            panelLayout.spacing = 14f;
            panelLayout.childControlWidth = true;
            panelLayout.childControlHeight = true;
            panelLayout.childForceExpandWidth = true;
            panelLayout.childForceExpandHeight = false;

            BuildHeader(panelFillGo.transform);
            BuildSaveNameSection(panelFillGo.transform);
            BuildOrientationSection(panelFillGo.transform);
            BuildVoiceSection(panelFillGo.transform, voiceCount);

            if (_showOxygenDrainToggle)
            {
                BuildOxygenSection(panelFillGo.transform);
            }

            BuildFooter(panelFillGo.transform);
        }

        private void BuildHeader(Transform parent)
        {
            var headerGo = CreateUIObject("Header", parent);
            headerGo.AddComponent<Image>().color = ColHeaderBg;

            var headerVlg = headerGo.AddComponent<VerticalLayoutGroup>();
            headerVlg.padding = new RectOffset(14, 14, 10, 10);
            headerVlg.spacing = 2f;
            headerVlg.childControlWidth = true;
            headerVlg.childControlHeight = true;
            headerVlg.childForceExpandWidth = true;
            headerVlg.childForceExpandHeight = false;

            var title = CreateText("Title", headerGo.transform, "LYNX QUICK-START REGISTRATION", 21f, FontStyles.Bold, ColPanelBorder);
            title.alignment = TextAlignmentOptions.Left;

            string diffName = QuickStartFlow.GetDifficultyDisplayName(_difficulty).ToUpperInvariant();
            var subtitle = CreateText("Subtitle", headerGo.transform, $"DIFFICULTY: {diffName}", 14f, FontStyles.Normal, ColLabelText);
            subtitle.alignment = TextAlignmentOptions.Left;
        }

        private void BuildSaveNameSection(Transform parent)
        {
            var section = CreateSection(parent, "SaveNameSection", "CUTTER / SAVE NAME");

            var inputBorderGo = CreateUIObject("InputBorder", section);
            inputBorderGo.AddComponent<Image>().color = ColOptionSelBorder;
            var inputBorderLe = inputBorderGo.AddComponent<LayoutElement>();
            inputBorderLe.preferredHeight = 46f;

            var inputFillGo = CreateUIObject("InputFill", inputBorderGo.transform);
            var inputFillRect = inputFillGo.GetComponent<RectTransform>();
            StretchFull(inputFillRect, 2f);
            inputFillGo.AddComponent<Image>().color = ColInputBg;

            var viewportGo = CreateUIObject("Viewport", inputFillGo.transform);
            var viewportRect = viewportGo.GetComponent<RectTransform>();
            StretchFull(viewportRect);
            viewportRect.offsetMin = new Vector2(12f, 6f);
            viewportRect.offsetMax = new Vector2(-12f, -6f);
            viewportGo.AddComponent<RectMask2D>();

            var placeholder = CreateText("Placeholder", viewportGo.transform, "Enter cutter name...", 18f, FontStyles.Italic, ColMutedText);
            StretchFull(placeholder.rectTransform);
            placeholder.alignment = TextAlignmentOptions.MidlineLeft;
            placeholder.enableWordWrapping = false;

            var inputText = CreateText("Text", viewportGo.transform, string.Empty, 18f, FontStyles.Normal, Color.white);
            StretchFull(inputText.rectTransform);
            inputText.alignment = TextAlignmentOptions.MidlineLeft;
            inputText.enableWordWrapping = false;
            inputText.overflowMode = TextOverflowModes.Overflow;

            _nameInput = inputFillGo.AddComponent<TMP_InputField>();
            _nameInput.textViewport = viewportRect;
            _nameInput.textComponent = inputText;
            _nameInput.placeholder = placeholder;
            if (_font != null)
            {
                _nameInput.fontAsset = _font;
            }
            _nameInput.characterLimit = 24;
            _nameInput.lineType = TMP_InputField.LineType.SingleLine;
            _nameInput.caretColor = ColPanelBorder;
            _nameInput.selectionColor = new Color(0.89f, 0.75f, 0.22f, 0.35f);
            _nameInput.onValueChanged.AddListener(OnSaveNameChanged);

            _statusText = CreateText("StatusText", section, string.Empty, 13f, FontStyles.Normal, ColErrorText);
            _statusText.alignment = TextAlignmentOptions.Left;
            var statusLe = _statusText.gameObject.AddComponent<LayoutElement>();
            statusLe.preferredHeight = 18f;
        }

        private void BuildOrientationSection(Transform parent)
        {
            var section = CreateSection(parent, "OrientationSection", "CAMERA ORIENTATION (Y-AXIS)");
            var row = CreateHorizontalRow(section, 42f, 10f);

            _orientationStandardBtn = CreateOptionButton(row, "StandardBtn", "STANDARD", () =>
            {
                _invertYAxis = false;
                RefreshSelectionVisuals();
            });

            _orientationInvertedBtn = CreateOptionButton(row, "InvertedBtn", "INVERTED", () =>
            {
                _invertYAxis = true;
                RefreshSelectionVisuals();
            });
        }

        private void BuildVoiceSection(Transform parent, int voiceCount)
        {
            var section = CreateSection(parent, "VoiceSection", "CUTTER VOICE");
            var row = CreateHorizontalRow(section, 42f, 10f);

            _voiceButtons.Clear();
            for (int i = 0; i < voiceCount; i++)
            {
                int idx = i;
                var btn = CreateOptionButton(row, $"VoiceBtn_{idx + 1}", $"VOICE {idx + 1}", () =>
                {
                    _voiceIndex = idx;
                    RefreshSelectionVisuals();
                    QuickStartFlow.PreviewVoice(idx);
                });
                _voiceButtons.Add(btn);
            }
        }

        private void BuildOxygenSection(Transform parent)
        {
            var section = CreateSection(parent, "OxygenSection", "OXYGEN DRAIN (OPEN SHIFT)");
            var row = CreateHorizontalRow(section, 42f, 10f);

            _o2EnabledBtn = CreateOptionButton(row, "O2EnabledBtn", "ENABLED", () =>
            {
                _ignoreOxygenDrain = false;
                RefreshSelectionVisuals();
            });

            _o2DisabledBtn = CreateOptionButton(row, "O2DisabledBtn", "DISABLED", () =>
            {
                _ignoreOxygenDrain = true;
                RefreshSelectionVisuals();
            });
        }

        private void BuildFooter(Transform parent)
        {
            var spacer = CreateUIObject("FooterSpacer", parent);
            spacer.AddComponent<LayoutElement>().preferredHeight = 4f;

            var row = CreateHorizontalRow(parent, 48f, 12f);

            var cancelBtn = CreateOptionButton(row, "CancelBtn", "CANCEL", () =>
            {
                if (!_isSubmitting)
                {
                    Close();
                }
            });
            cancelBtn.Border.color = ColOptionIdleBorder;
            cancelBtn.Fill.color = ColOptionIdleBg;
            cancelBtn.Label.color = ColLabelText;

            var launchVisual = CreateOptionButton(row, "LaunchBtn", "LAUNCH TO HAB", OnLaunchClicked);
            _launchButton = launchVisual.Button;
            _launchBorder = launchVisual.Border;
            _launchFill = launchVisual.Fill;
            _launchText = launchVisual.Label;
            _launchText.fontSize = 17f;
        }

        private void OnSaveNameChanged(string value)
        {
            string sanitized = QuickStartFlow.SanitizeProfileName(value);
            if (!string.Equals(sanitized, value, StringComparison.Ordinal))
            {
                _nameInput.SetTextWithoutNotify(sanitized);
            }

            ValidateAndUpdateLaunchState();
        }

        private void ValidateAndUpdateLaunchState()
        {
            bool valid = QuickStartFlow.ValidateProfileName(_nameInput != null ? _nameInput.text : string.Empty, out _, out string err);
            if (_statusText != null)
            {
                _statusText.text = valid ? string.Empty : err;
            }

            SetLaunchInteractable(valid && !_isSubmitting);
        }

        private void SetLaunchInteractable(bool interactable)
        {
            if (_launchButton == null)
            {
                return;
            }

            _launchButton.interactable = interactable;
            _launchBorder.color = interactable ? ColPanelBorder : ColOptionIdleBorder;
            _launchFill.color = interactable ? ColLaunchBg : ColLaunchDisabledBg;
            _launchText.color = interactable ? ColLaunchText : ColLaunchDisabledText;
        }

        private void RefreshSelectionVisuals()
        {
            SetOptionSelected(_orientationStandardBtn, !_invertYAxis);
            SetOptionSelected(_orientationInvertedBtn, _invertYAxis);

            for (int i = 0; i < _voiceButtons.Count; i++)
            {
                SetOptionSelected(_voiceButtons[i], i == _voiceIndex);
            }

            if (_o2EnabledBtn != null && _o2DisabledBtn != null)
            {
                SetOptionSelected(_o2EnabledBtn, !_ignoreOxygenDrain);
                SetOptionSelected(_o2DisabledBtn, _ignoreOxygenDrain);
            }
        }

        private void OnLaunchClicked()
        {
            if (_isSubmitting)
            {
                return;
            }

            _isSubmitting = true;
            SetLaunchInteractable(false);
            if (_launchText != null)
            {
                _launchText.text = "LAUNCHING...";
            }

            string rawName = _nameInput != null ? _nameInput.text : string.Empty;
            if (!QuickStartFlow.TryCreateAndLaunchProfile(
                    rawName,
                    _difficulty,
                    _invertYAxis,
                    _voiceIndex,
                    _ignoreOxygenDrain,
                    out string errorMessage))
            {
                _isSubmitting = false;
                if (_launchText != null)
                {
                    _launchText.text = "LAUNCH TO HAB";
                }
                if (_statusText != null)
                {
                    _statusText.text = errorMessage;
                }
                ValidateAndUpdateLaunchState();
                return;
            }

            Close();
        }

        private Transform CreateSection(Transform parent, string name, string heading)
        {
            var go = CreateUIObject(name, parent);
            var vlg = go.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 6f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            var label = CreateText("Label", go.transform, heading, 13f, FontStyles.Bold, ColLabelText);
            label.alignment = TextAlignmentOptions.Left;
            return go.transform;
        }

        private static Transform CreateHorizontalRow(Transform parent, float height, float spacing)
        {
            var rowGo = CreateUIObject("Row", parent);
            var hlg = rowGo.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = spacing;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = true;
            hlg.childForceExpandHeight = true;

            var le = rowGo.AddComponent<LayoutElement>();
            le.preferredHeight = height;
            return rowGo.transform;
        }

        private OptionButtonVisual CreateOptionButton(Transform parent, string name, string text, Action onClick)
        {
            var borderGo = CreateUIObject(name, parent);
            var borderImg = borderGo.AddComponent<Image>();
            borderImg.color = ColOptionIdleBorder;

            var fillGo = CreateUIObject("Fill", borderGo.transform);
            StretchFull(fillGo.GetComponent<RectTransform>(), 2f);
            var fillImg = fillGo.AddComponent<Image>();
            fillImg.color = ColOptionIdleBg;

            var btn = borderGo.AddComponent<Button>();
            btn.targetGraphic = fillImg;
            btn.onClick.AddListener(() => onClick?.Invoke());

            var label = CreateText("Label", fillGo.transform, text, 15f, FontStyles.Bold, ColLabelText);
            StretchFull(label.rectTransform);
            label.alignment = TextAlignmentOptions.Center;

            return new OptionButtonVisual
            {
                Button = btn,
                Border = borderImg,
                Fill = fillImg,
                Label = label
            };
        }

        private static void SetOptionSelected(OptionButtonVisual visual, bool selected)
        {
            if (visual == null)
            {
                return;
            }

            visual.Border.color = selected ? ColOptionSelBorder : ColOptionIdleBorder;
            visual.Fill.color = selected ? ColOptionSelBg : ColOptionIdleBg;
            visual.Label.color = selected ? ColPanelBorder : ColLabelText;
        }

        private TextMeshProUGUI CreateText(string name, Transform parent, string content, float fontSize, FontStyles style, Color color)
        {
            var go = CreateUIObject(name, parent);
            var tmp = go.AddComponent<TextMeshProUGUI>();
            if (_font != null)
            {
                tmp.font = _font;
            }
            tmp.text = content;
            tmp.fontSize = fontSize;
            tmp.fontStyle = style;
            tmp.color = color;
            tmp.raycastTarget = false;
            return tmp;
        }

        private static GameObject CreateUIObject(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return go;
        }

        private static void StretchFull(RectTransform rect, float inset = 0f)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(inset, inset);
            rect.offsetMax = new Vector2(-inset, -inset);
        }

        private static TMP_FontAsset ResolveFont(FrontEndProfileUIController controller)
        {
            if (controller != null && sVersionTextRef != null)
            {
                var verText = sVersionTextRef(controller);
                if (verText != null && verText.font != null)
                {
                    return verText.font;
                }
            }

            var anyTmp = FindObjectOfType<TextMeshProUGUI>();
            if (anyTmp != null && anyTmp.font != null)
            {
                return anyTmp.font;
            }

            return TMP_Settings.defaultFontAsset;
        }

        private static AccessTools.FieldRef<T, TField> SafeFieldRef<T, TField>(string fieldName)
        {
            try { return AccessTools.FieldRefAccess<T, TField>(fieldName); }
            catch { return null; }
        }
    }
}
