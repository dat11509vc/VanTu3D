using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using VanTu.UX00R02B;

namespace VanTu.MP1
{
    internal sealed class CharacterCreationView
    {
        private static readonly Color Surface = new Color(.09f, .13f, .11f);
        private static readonly Color Field = new Color(.16f, .21f, .18f);
        private static readonly Color Accent = new Color(.39f, .53f, .41f);
        private static readonly Color Ink = new Color(.95f, .92f, .83f);
        private static readonly Color Subtle = new Color(.72f, .76f, .69f);
        private readonly UXApp app;
        private readonly RectTransform root;
        private readonly Text heading, hint, prompt, message, action;
        private readonly Text[] rowLabels = new Text[3];
        private readonly Button[][] rows = new Button[3][];
        private readonly Button[] languages = new Button[3];
        private readonly Button submit, cancel;
        private readonly InputField name;
        private readonly RawImage preview;
        private Rect previousSafe;
        private int previousWidth, previousHeight;
        private int body, hair, outfit;
        private CharacterProfileStatus status;
        private bool invalidName, editSaveFailed, unsavedBack;
        private string nameDraft = "";

        public CharacterCreationView(UXApp app, Texture portrait, Action<int, int> select,
            Action<float> rotate, Action<string> confirm, Action cancelEdit = null)
        {
            this.app = app;
            var canvas = new GameObject("MP1 character creation", typeof(RectTransform),
                typeof(Canvas), typeof(GraphicRaycaster));
            root = canvas.GetComponent<RectTransform>();
            canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.GetComponent<Canvas>().sortingOrder = 120;
            var background = Node("Backdrop").gameObject.AddComponent<Image>();
            background.color = Surface;
            background.rectTransform.anchorMin = Vector2.zero;
            background.rectTransform.anchorMax = Vector2.one;
            background.rectTransform.offsetMax = background.rectTransform.offsetMin = Vector2.zero;

            heading = Label(Node("Title"), TextAnchor.MiddleLeft);
            heading.fontStyle = FontStyle.Bold;
            hint = Label(Node("Preview hint"), TextAnchor.MiddleCenter);
            prompt = Label(Node("Name label"), TextAnchor.MiddleLeft);
            message = Label(Node("Profile message"), TextAnchor.MiddleLeft);
            message.color = new Color(.98f, .78f, .49f);
            string[] locales = { "vi", "en", "zh-Hans" };
            string[] languageNames = { "VI", "EN", "简中" };
            for (int i = 0; i < languages.Length; i++)
            {
                int index = i;
                languages[i] = MakeButton("Language " + locales[i], () =>
                {
                    app.ChangeLocale(locales[index]);
                    Refresh(body, hair, outfit, status);
                });
                languages[i].GetComponentInChildren<Text>().text = languageNames[i];
            }
            preview = Node("3D preview").gameObject.AddComponent<RawImage>();
            preview.texture = portrait;
            var drag = new EventTrigger.Entry { eventID = EventTriggerType.Drag };
            drag.callback.AddListener(data => rotate(((PointerEventData)data).delta.x));
            preview.gameObject.AddComponent<EventTrigger>().triggers.Add(drag);

            var box = Node("Character name");
            var image = box.gameObject.AddComponent<Image>();
            image.color = Field;
            var value = Label(Inside(box, "Name value", 10), TextAnchor.MiddleLeft);
            var placeholder = Label(Inside(box, "Name placeholder", 10), TextAnchor.MiddleLeft);
            placeholder.color = Subtle;
            name = box.gameObject.AddComponent<InputField>();
            name.targetGraphic = image;
            name.textComponent = value;
            name.placeholder = placeholder;
            name.characterLimit = CharacterProfile.MaxNameLength * 8;
            name.lineType = InputField.LineType.SingleLine;
            name.onEndEdit.AddListener(_ =>
            {
                // UGUI restores the original text when the keyboard reports
                // Cancel. Keep the last text the player entered in this form.
                if (name.wasCanceled) name.SetTextWithoutNotify(nameDraft);
            });
            name.onValueChanged.AddListener(value =>
            {
                if ((name.wasCanceled && !name.isFocused) ||
                    name.touchScreenKeyboard?.status == TouchScreenKeyboard.Status.Canceled)
                    return;
                nameDraft = value;
                if (invalidName || editSaveFailed || unsavedBack)
                {
                    invalidName = false;
                    editSaveFailed = false;
                    unsavedBack = false;
                    Refresh(body, hair, outfit, status);
                }
            });

            for (int field = 0; field < rows.Length; field++)
            {
                int group = field;
                rowLabels[field] = Label(Node("Option title " + field), TextAnchor.MiddleLeft);
                rows[field] = new Button[field == 0 ? 2 : 3];
                for (int i = 0; i < rows[field].Length; i++)
                {
                    int index = i;
                    rows[field][i] = MakeButton("Appearance " + field + " " + i, () => select(group, index));
                }
            }
            submit = MakeButton("Enter temple", () => confirm(nameDraft));
            action = submit.GetComponentInChildren<Text>();
            action.fontStyle = FontStyle.Bold;
            submit.image.color = Accent;
            if (cancelEdit != null)
                cancel = MakeButton("Cancel visitor edit", cancelEdit);
            Layout(app.Safe, app.Width, app.Height);
        }

        public string DisplayName => nameDraft;

        public void SetName(string value)
        {
            name.SetTextWithoutNotify(value);
            nameDraft = name.text;
        }

        public bool DismissNameInput()
        {
            if (!name.isFocused) return false;
            name.DeactivateInputField();
            return true;
        }

        public void ShowUnsavedBack()
        {
            unsavedBack = true;
            Refresh(body, hair, outfit, status);
        }

        private string T(string vi, string en, string zh)
        {
            return app.Prefs.locale == "zh-Hans" ? zh : app.Prefs.locale == "en" ? en : vi;
        }

        public void Refresh(int newBody, int newHair, int newOutfit, CharacterProfileStatus newStatus)
        {
            body = newBody;
            hair = newHair;
            outfit = newOutfit;
            status = newStatus;
            heading.text = cancel ? T("Chỉnh nhân vật", "Edit visitor", "编辑角色") :
                T("Tạo nhân vật", "Create your visitor", "创建角色");
            hint.text = T("Vuốt để xoay nhân vật", "Drag to rotate", "滑动旋转角色");
            prompt.text = T("Tên nhân vật", "Character name", "角色名称");
            ((Text)name.placeholder).text = T("Nhập tên của bạn", "Enter your name", "输入角色名称");
            rowLabels[0].text = T("Nhân vật", "Body", "体型");
            rowLabels[1].text = T("Kiểu tóc", "Hair", "发型");
            rowLabels[2].text = T("Trang phục", "Clothing", "服装");
            SetRow(0, body, T("Nam", "Male", "男"), T("Nữ", "Female", "女"));
            SetRow(1, hair, T("Ngắn", "Short", "短发"), T("Ngang vai", "Shoulder", "齐肩"),
                T("Buộc gọn", "Tied", "束发"));
            SetRow(2, outfit, T("Áo lam", "Blue-grey", "青灰衣"), T("Áo vải", "Linen", "麻布衣"),
                T("Áo dài thân", "Long tunic", "长衫"));
            int activeLocale = app.Prefs.locale == "en" ? 1 : app.Prefs.locale == "zh-Hans" ? 2 : 0;
            for (int i = 0; i < languages.Length; i++)
                languages[i].image.color = i == activeLocale ? Accent : Field;

            action.text = cancel ? T("Lưu thay đổi", "Save changes", "保存修改") : status == CharacterProfileStatus.Unavailable
                ? T("Thử lại", "Try again", "重试") : T("Vào chùa", "Enter the temple", "进入寺院");
            if (cancel)
                cancel.GetComponentInChildren<Text>().text = T("Hủy", "Cancel", "取消");
            name.interactable = status != CharacterProfileStatus.Unavailable &&
                status != CharacterProfileStatus.UnsupportedVersion;
            foreach (var row in rows)
            foreach (var option in row)
                option.interactable = status != CharacterProfileStatus.Unavailable;
            message.text = status switch
            {
                CharacterProfileStatus.UnsupportedVersion => T("Hồ sơ thuộc phiên bản khác. Có thể vào chùa ở chế độ khách.",
                    "This profile uses another version. You can continue as a guest.", "角色资料版本不同，可作为访客进入。"),
                CharacterProfileStatus.Unavailable => T("Chưa mở được hồ sơ trên thiết bị.", "Profile storage is unavailable.", "暂时无法访问本地资料。"),
                _ when invalidName => T("Dùng 1–24 ký tự có chữ. Có thể thêm số, dấu cách hoặc gạch nối.",
                    "Use 1–24 characters with letters. Digits, spaces and hyphens are allowed.", "请输入 1–24 个字符，需包含文字，可加数字、空格或连字符。"),
                _ when editSaveFailed => T("Chưa lưu được. Hãy thử lại hoặc hủy.",
                    "Changes could not be saved. Try again or cancel.", "无法保存修改。请重试或取消。"),
                _ when unsavedBack => T("Bạn có thay đổi chưa lưu. Chọn Lưu thay đổi hoặc Hủy.",
                    "You have unsaved changes. Choose Save changes or Cancel.", "有未保存的修改，请选择保存修改或取消。"),
                _ => ""
            };
        }

        public void ShowInvalidName()
        {
            invalidName = true;
            editSaveFailed = false;
            Refresh(body, hair, outfit, status);
        }

        public void ShowEditSaveFailure()
        {
            invalidName = false;
            editSaveFailed = true;
            Refresh(body, hair, outfit, status);
        }

        public void Layout(Rect safe, int width, int height)
        {
            if (safe == previousSafe && width == previousWidth && height == previousHeight)
                return;
            previousSafe = safe;
            previousWidth = width;
            previousHeight = height;
            bool portrait = width < height;
            float scale = Mathf.Max(.1f, Mathf.Min(safe.width / (portrait ? 360 : 670),
                safe.height / (portrait ? 650 : 430)));
            float pad = 16 * scale;
            float available = safe.width - 2 * pad;
            float left = safe.xMin + pad;
            float top = safe.yMax - pad;
            float bottom = safe.yMin + pad;
            float formWidth = portrait ? available : Mathf.Min(420 * scale, available * .50f);
            float formX = portrait ? left : safe.xMax - pad - formWidth;
            float formTop = portrait ? bottom + 308 * scale : top - 49 * scale;

            Place(heading, new Rect(left, top - 38 * scale, available - 132 * scale, 38 * scale), 24, scale);
            for (int i = 0; i < languages.Length; i++)
            {
                Place(languages[i], new Rect(safe.xMax - pad - (3 - i) * 42 * scale, top - 35 * scale,
                    38 * scale, 35 * scale), 13, scale);
            }

            float previewWidth = portrait ? available : formX - left - 16 * scale;
            float previewBottom = portrait ? formTop + 29 * scale : bottom + 29 * scale;
            float previewSize = Mathf.Max(1, Mathf.Min(previewWidth, top - 48 * scale - previewBottom));
            float previewX = left + (previewWidth - previewSize) * .5f;
            AdaptiveHud.Place(preview.rectTransform, new Rect(previewX, previewBottom, previewSize, previewSize));
            Place(hint, new Rect(left, previewBottom - 27 * scale, previewWidth, 25 * scale), 12, scale);
            Place(prompt, new Rect(formX, formTop - 19 * scale, formWidth, 19 * scale), 13, scale);
            AdaptiveHud.Place((RectTransform)name.transform, new Rect(formX, formTop - 60 * scale, formWidth, 39 * scale));
            name.textComponent.fontSize = ((Text)name.placeholder).fontSize = FontSize(16, scale);

            for (int field = 0; field < rows.Length; field++)
            {
                float y = formTop - (67 + 56 * field) * scale;
                Place(rowLabels[field], new Rect(formX, y - 15 * scale, formWidth, 16 * scale), 12, scale);
                int count = rows[field].Length;
                float gap = 5 * scale;
                float segment = (formWidth - gap * (count - 1)) / count;
                for (int i = 0; i < count; i++)
                    Place(rows[field][i], new Rect(formX + (segment + gap) * i, y - 53 * scale,
                        segment, 35 * scale), 13, scale);
            }

            Place(message, new Rect(formX, formTop - 261 * scale, formWidth, 30 * scale), 11, scale);
            float cancelWidth = cancel ? formWidth * .32f : 0;
            float actionGap = cancel ? 6 * scale : 0;
            if (cancel)
                Place(cancel, new Rect(formX, formTop - 308 * scale, cancelWidth, 45 * scale), 16, scale);
            Place(submit, new Rect(formX + cancelWidth + actionGap, formTop - 308 * scale,
                formWidth - cancelWidth - actionGap, 45 * scale), 17, scale);
        }

        public void Dispose()
        {
            root.gameObject.SetActive(false);
            UnityEngine.Object.Destroy(root.gameObject);
        }

        private RectTransform Node(string label)
        {
            var node = new GameObject(label, typeof(RectTransform)).GetComponent<RectTransform>();
            node.SetParent(root, false);
            return node;
        }

        private static RectTransform Inside(RectTransform parent, string label, float padding)
        {
            var node = new GameObject(label, typeof(RectTransform)).GetComponent<RectTransform>();
            node.SetParent(parent, false);
            node.anchorMin = Vector2.zero;
            node.anchorMax = Vector2.one;
            node.offsetMin = new Vector2(padding, 1);
            node.offsetMax = new Vector2(-padding, -1);
            return node;
        }

        private Text Label(RectTransform node, TextAnchor alignment)
        {
            var text = node.gameObject.AddComponent<Text>();
            text.font = app.UIFont;
            text.color = Ink;
            text.alignment = alignment;
            text.raycastTarget = false;
            return text;
        }

        private Button MakeButton(string id, Action callback)
        {
            var node = Node(id);
            var image = node.gameObject.AddComponent<Image>();
            image.color = Field;
            var button = node.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(() => callback());
            Label(Inside(node, "Label", 2), TextAnchor.MiddleCenter);
            return button;
        }

        private void SetRow(int field, int active, params string[] labels)
        {
            for (int i = 0; i < labels.Length; i++)
            {
                rows[field][i].image.color = i == active ? Accent : Field;
                rows[field][i].GetComponentInChildren<Text>().text = labels[i];
            }
        }

        private static int FontSize(int size, float scale) => Mathf.Max(1, Mathf.RoundToInt(size * scale));
        private static void Place(Text text, Rect rect, int size, float scale)
        {
            AdaptiveHud.Place(text.rectTransform, rect);
            text.fontSize = FontSize(size, scale);
        }

        private static void Place(Button button, Rect rect, int size, float scale)
        {
            AdaptiveHud.Place((RectTransform)button.transform, rect);
            button.GetComponentInChildren<Text>().fontSize = FontSize(size, scale);
        }
    }
}
