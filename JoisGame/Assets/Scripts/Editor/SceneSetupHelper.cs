#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Jois.UI;
using Jois.Level;
using Jois.Audio;

namespace Jois.Editor
{
    public static class SceneSetupHelper
    {
        [MenuItem("Tools/Jois/0. Настроить ВСЁ сразу (UI + Деревня + Уроки)", false, 0)]
        [MenuItem("Window/Jois/0. Настроить ВСЁ сразу (UI + Деревня + Уроки)", false, 0)]
        public static void SetupEverything()
        {
            GenerateAllLessonAssets();
            CreateLessonUI();
            CreateVillageOfHouses();
            Debug.Log("[Jois] Полная настройка проекта завершена (Уроки + UI + Деревня)!");
        }

        private static Sprite GetOrCreateRoundedSprite(string pngPath = "Assets/Data/Village/RoundedRect.png")
        {
            EnsureFolder("Assets", "Data");
            EnsureFolder("Assets/Data", "Village");

            if (!System.IO.File.Exists(pngPath))
            {
                int size = 64;
                int radius = 14;
                Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
                float rSq = radius * radius;

                for (int y = 0; y < size; y++)
                {
                    for (int x = 0; x < size; x++)
                    {
                        float alpha = 1f;
                        int cx = x < radius ? radius : (x >= size - radius ? size - radius - 1 : x);
                        int cy = y < radius ? radius : (y >= size - radius ? size - radius - 1 : y);

                        if (cx != x && cy != y)
                        {
                            float dx = x - cx;
                            float dy = y - cy;
                            float dist = Mathf.Sqrt(dx * dx + dy * dy);
                            alpha = Mathf.Clamp01(radius - dist + 0.5f);
                        }
                        tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                    }
                }
                tex.Apply();
                System.IO.File.WriteAllBytes(pngPath, tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
                AssetDatabase.ImportAsset(pngPath, ImportAssetOptions.ForceUpdate);
            }

            var importer = AssetImporter.GetAtPath(pngPath) as TextureImporter;
            if (importer != null)
            {
                bool needsReimport = importer.textureType != TextureImporterType.Sprite ||
                                     importer.spriteImportMode != SpriteImportMode.Single ||
                                     importer.spriteBorder != new Vector4(14, 14, 14, 14);
                if (needsReimport)
                {
                    importer.textureType = TextureImporterType.Sprite;
                    importer.spriteImportMode = SpriteImportMode.Single;
                    importer.spriteBorder = new Vector4(14, 14, 14, 14);
                    importer.mipmapEnabled = false;
                    importer.SaveAndReimport();
                }
            }

            return AssetDatabase.LoadAssetAtPath<Sprite>(pngPath);
        }

        private static void ApplyRoundedStyle(Image img, Sprite roundedSprite, Color borderColor, float borderThickness = 2f)
        {
            if (img != null && roundedSprite != null)
            {
                img.sprite = roundedSprite;
                img.type = Image.Type.Sliced;
            }
            if (img != null && borderColor.a > 0f)
            {
                var outline = img.gameObject.GetComponent<Outline>();
                if (outline == null) outline = img.gameObject.AddComponent<Outline>();
                outline.effectColor = borderColor;
                outline.effectDistance = new Vector2(borderThickness, -borderThickness);
            }
        }

        [MenuItem("Tools/Jois/1. Создать или обновить Canvas (UI Урока + HUD)", false, 1)]
        [MenuItem("Window/Jois/1. Создать или обновить Canvas (UI Урока + HUD)", false, 1)]
        public static void CreateLessonUI()
        {
            Sprite roundedSprite = GetOrCreateRoundedSprite();
            // 1. Ensure ProgressionManager & AudioManager in scene
            var progManager = Object.FindAnyObjectByType<ProgressionManager>();
            if (progManager == null)
            {
                var mgrObj = new GameObject("ProgressionManager");
                progManager = mgrObj.AddComponent<ProgressionManager>();
                Undo.RegisterCreatedObjectUndo(mgrObj, "Create ProgressionManager");
            }

            var audioManager = Object.FindAnyObjectByType<AudioManager>();
            if (audioManager == null)
            {
                var audioObj = new GameObject("AudioManager");
                audioManager = audioObj.AddComponent<AudioManager>();
                Undo.RegisterCreatedObjectUndo(audioObj, "Create AudioManager");
            }

            // 2. Find or create Canvas
            Canvas canvas = Object.FindAnyObjectByType<Canvas>();
            GameObject canvasObj;

            if (canvas == null)
            {
                canvasObj = new GameObject("LessonCanvas");
                canvas = canvasObj.AddComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                var scaler = canvasObj.AddComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920, 1080);
                scaler.matchWidthOrHeight = 0.5f;
                canvasObj.AddComponent<GraphicRaycaster>();
                Undo.RegisterCreatedObjectUndo(canvasObj, "Create Canvas");
            }
            else
            {
                canvasObj = canvas.gameObject;
            }

            // 3. Ensure EventSystem with Input System UI module
            var eventSystem = Object.FindAnyObjectByType<UnityEngine.EventSystems.EventSystem>();
            if (eventSystem == null)
            {
                var eventSystemObj = new GameObject("EventSystem");
                eventSystemObj.AddComponent<UnityEngine.EventSystems.EventSystem>();
#if ENABLE_INPUT_SYSTEM
                eventSystemObj.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
#else
                eventSystemObj.AddComponent<UnityEngine.EventSystems.StandaloneInputModule>();
#endif
                Undo.RegisterCreatedObjectUndo(eventSystemObj, "Create EventSystem");
            }

            // 4. Add or get LessonUI component
            var lessonUI = canvasObj.GetComponent<LessonUI>();
            if (lessonUI == null)
            {
                lessonUI = canvasObj.AddComponent<LessonUI>();
            }

            // 5. Prompt / Toast Notification Panel (Bottom-center card with accent stripe)
            Transform existingPrompt = canvasObj.transform.Find("PromptPanel");
            if (existingPrompt != null) Object.DestroyImmediate(existingPrompt.gameObject);

            GameObject promptObj = new GameObject("PromptPanel");
            promptObj.transform.SetParent(canvasObj.transform, false);
            var promptRect = promptObj.AddComponent<RectTransform>();
            promptRect.anchorMin = new Vector2(0.5f, 0.11f);
            promptRect.anchorMax = new Vector2(0.5f, 0.11f);
            promptRect.pivot = new Vector2(0.5f, 0.5f);
            promptRect.sizeDelta = new Vector2(740, 72);

            var promptBg = promptObj.AddComponent<Image>();
            promptBg.color = new Color(0.09f, 0.13f, 0.20f, 0.94f);
            ApplyRoundedStyle(promptBg, roundedSprite, new Color(0.32f, 0.68f, 0.95f, 0.75f), 2f);

            // Left vertical accent bar inside toast notification
            GameObject accentObj = new GameObject("AccentBar");
            accentObj.transform.SetParent(promptObj.transform, false);
            var accentRect = accentObj.AddComponent<RectTransform>();
            accentRect.anchorMin = new Vector2(0f, 0.14f);
            accentRect.anchorMax = new Vector2(0f, 0.86f);
            accentRect.pivot = new Vector2(0f, 0.5f);
            accentRect.anchoredPosition = new Vector2(14f, 0f);
            accentRect.sizeDelta = new Vector2(8f, 0f);
            var accentImg = accentObj.AddComponent<Image>();
            accentImg.color = new Color(0.32f, 0.76f, 1f, 1f);
            ApplyRoundedStyle(accentImg, roundedSprite, Color.clear);
            accentImg.raycastTarget = false;

            GameObject promptTextObj = new GameObject("Text");
            promptTextObj.transform.SetParent(promptObj.transform, false);
            var promptTextRect = promptTextObj.AddComponent<RectTransform>();
            promptTextRect.anchorMin = Vector2.zero;
            promptTextRect.anchorMax = Vector2.one;
            promptTextRect.offsetMin = new Vector2(36, 8);
            promptTextRect.offsetMax = new Vector2(-24, -8);
            var promptTmp = promptTextObj.AddComponent<TextMeshProUGUI>();
            promptTmp.text = "Нажмите [E], чтобы открыть урок";
            promptTmp.fontSize = 24;
            promptTmp.fontStyle = FontStyles.Bold;
            promptTmp.alignment = TextAlignmentOptions.Center;
            promptTmp.color = Color.white;
            promptTmp.raycastTarget = false;

            // 6. HUD Panel (Top-left)
            Transform existingHUD = canvasObj.transform.Find("HUDPanel");
            if (existingHUD != null) Object.DestroyImmediate(existingHUD.gameObject);

            GameObject hudObj = new GameObject("HUDPanel");
            hudObj.transform.SetParent(canvasObj.transform, false);
            var hudRect = hudObj.AddComponent<RectTransform>();
            hudRect.anchorMin = new Vector2(0.02f, 0.91f);
            hudRect.anchorMax = new Vector2(0.28f, 0.97f);
            hudRect.pivot = new Vector2(0f, 1f);
            hudRect.sizeDelta = Vector2.zero;

            var hudBg = hudObj.AddComponent<Image>();
            hudBg.color = new Color(0.10f, 0.13f, 0.19f, 0.90f);
            ApplyRoundedStyle(hudBg, roundedSprite, new Color(0.30f, 0.65f, 0.95f, 0.55f), 1.5f);

            GameObject hudTextObj = new GameObject("HUDText");
            hudTextObj.transform.SetParent(hudObj.transform, false);
            var hudTextRect = hudTextObj.AddComponent<RectTransform>();
            hudTextRect.anchorMin = Vector2.zero;
            hudTextRect.anchorMax = Vector2.one;
            hudTextRect.offsetMin = new Vector2(18, 0);
            hudTextRect.offsetMax = new Vector2(-18, 0);
            var hudTmp = hudTextObj.AddComponent<TextMeshProUGUI>();
            hudTmp.text = "Прогресс: 1 / 10 уровней";
            hudTmp.fontSize = 22;
            hudTmp.fontStyle = FontStyles.Bold;
            hudTmp.alignment = TextAlignmentOptions.MidlineLeft;
            hudTmp.color = new Color(0.4f, 0.85f, 1f, 1f);
            hudTmp.raycastTarget = false;

            // 7. Modal Window Panel (2-column layout)
            Transform existingWindow = canvasObj.transform.Find("LessonModalWindow");
            if (existingWindow != null) Object.DestroyImmediate(existingWindow.gameObject);

            GameObject windowObj = new GameObject("LessonModalWindow");
            windowObj.transform.SetParent(canvasObj.transform, false);
            var winRect = windowObj.AddComponent<RectTransform>();
            winRect.anchorMin = new Vector2(0.5f, 0.5f);
            winRect.anchorMax = new Vector2(0.5f, 0.5f);
            winRect.pivot = new Vector2(0.5f, 0.5f);
            winRect.sizeDelta = new Vector2(1280, 760);

            var winBg = windowObj.AddComponent<Image>();
            winBg.color = new Color(0.09f, 0.11f, 0.16f, 0.98f);
            ApplyRoundedStyle(winBg, roundedSprite, new Color(0.30f, 0.68f, 0.98f, 0.65f), 2.5f);

            // Title
            GameObject titleObj = new GameObject("TitleText");
            titleObj.transform.SetParent(windowObj.transform, false);
            var titleRect = titleObj.AddComponent<RectTransform>();
            titleRect.anchorMin = new Vector2(0.04f, 0.90f);
            titleRect.anchorMax = new Vector2(0.96f, 0.98f);
            titleRect.sizeDelta = Vector2.zero;
            var titleTmp = titleObj.AddComponent<TextMeshProUGUI>();
            titleTmp.text = "Урок 1: Введение в C++";
            titleTmp.fontSize = 34;
            titleTmp.fontStyle = FontStyles.Bold;
            titleTmp.alignment = TextAlignmentOptions.MidlineLeft;
            titleTmp.color = new Color(0.35f, 0.78f, 1f, 1f);

            // Left Column (Theory Card)
            GameObject theoryCard = new GameObject("TheoryCard");
            theoryCard.transform.SetParent(windowObj.transform, false);
            var theoryCardRect = theoryCard.AddComponent<RectTransform>();
            theoryCardRect.anchorMin = new Vector2(0.04f, 0.14f);
            theoryCardRect.anchorMax = new Vector2(0.48f, 0.88f);
            theoryCardRect.sizeDelta = Vector2.zero;

            var theoryCardBg = theoryCard.AddComponent<Image>();
            theoryCardBg.color = new Color(0.13f, 0.16f, 0.22f, 0.90f);
            ApplyRoundedStyle(theoryCardBg, roundedSprite, new Color(0.24f, 0.30f, 0.42f, 0.6f), 1.5f);

            GameObject theoryTextObj = new GameObject("TheoryText");
            theoryTextObj.transform.SetParent(theoryCard.transform, false);
            var theoryTextRect = theoryTextObj.AddComponent<RectTransform>();
            theoryTextRect.anchorMin = Vector2.zero;
            theoryTextRect.anchorMax = Vector2.one;
            theoryTextRect.offsetMin = new Vector2(22, 22);
            theoryTextRect.offsetMax = new Vector2(-22, -22);
            var theoryTmp = theoryTextObj.AddComponent<TextMeshProUGUI>();
            theoryTmp.text = "Теоретический материал урока...";
            theoryTmp.fontSize = 22;
            theoryTmp.lineSpacing = 4f;
            theoryTmp.alignment = TextAlignmentOptions.TopLeft;
            theoryTmp.color = new Color(0.9f, 0.92f, 0.96f, 1f);

            // Right Column (Challenge Area)
            GameObject taskCard = new GameObject("TaskCard");
            taskCard.transform.SetParent(windowObj.transform, false);
            var taskCardRect = taskCard.AddComponent<RectTransform>();
            taskCardRect.anchorMin = new Vector2(0.51f, 0.27f);
            taskCardRect.anchorMax = new Vector2(0.96f, 0.88f);
            taskCardRect.sizeDelta = Vector2.zero;

            var taskCardBg = taskCard.AddComponent<Image>();
            taskCardBg.color = new Color(0.12f, 0.15f, 0.21f, 0.92f);
            ApplyRoundedStyle(taskCardBg, roundedSprite, new Color(0.26f, 0.40f, 0.60f, 0.65f), 1.5f);

            // 7.1 Quiz Container
            GameObject quizCont = new GameObject("QuizContainer");
            quizCont.transform.SetParent(taskCard.transform, false);
            var quizRect = quizCont.AddComponent<RectTransform>();
            quizRect.anchorMin = Vector2.zero;
            quizRect.anchorMax = Vector2.one;
            quizRect.offsetMin = new Vector2(20, 18);
            quizRect.offsetMax = new Vector2(-20, -18);

            GameObject quizQObj = new GameObject("QuestionText");
            quizQObj.transform.SetParent(quizCont.transform, false);
            var quizQRect = quizQObj.AddComponent<RectTransform>();
            quizQRect.anchorMin = new Vector2(0f, 0.65f);
            quizQRect.anchorMax = new Vector2(1f, 1f);
            quizQRect.sizeDelta = Vector2.zero;
            var quizQTmp = quizQObj.AddComponent<TextMeshProUGUI>();
            quizQTmp.text = "Вопрос испытания?";
            quizQTmp.fontSize = 24;
            quizQTmp.fontStyle = FontStyles.Bold;
            quizQTmp.alignment = TextAlignmentOptions.TopLeft;
            quizQTmp.color = Color.white;

            GameObject quizOpts = new GameObject("OptionsParent");
            quizOpts.transform.SetParent(quizCont.transform, false);
            var quizOptsRect = quizOpts.AddComponent<RectTransform>();
            quizOptsRect.anchorMin = new Vector2(0f, 0f);
            quizOptsRect.anchorMax = new Vector2(1f, 0.62f);
            quizOptsRect.sizeDelta = Vector2.zero;
            var quizLayout = quizOpts.AddComponent<VerticalLayoutGroup>();
            quizLayout.spacing = 12;
            quizLayout.childControlHeight = true;
            quizLayout.childControlWidth = true;
            quizLayout.childForceExpandHeight = false;

            // 7.2 Bug Container
            GameObject bugCont = new GameObject("BugContainer");
            bugCont.transform.SetParent(taskCard.transform, false);
            var bugRect = bugCont.AddComponent<RectTransform>();
            bugRect.anchorMin = Vector2.zero;
            bugRect.anchorMax = Vector2.one;
            bugRect.offsetMin = new Vector2(20, 16);
            bugRect.offsetMax = new Vector2(-20, -16);

            GameObject bugTObj = new GameObject("BugTaskText");
            bugTObj.transform.SetParent(bugCont.transform, false);
            var bugTRect = bugTObj.AddComponent<RectTransform>();
            bugTRect.anchorMin = new Vector2(0f, 0.84f);
            bugTRect.anchorMax = new Vector2(1f, 1f);
            bugTRect.sizeDelta = Vector2.zero;
            var bugTTmp = bugTObj.AddComponent<TextMeshProUGUI>();
            bugTTmp.text = "Найдите строку с ошибкой в коде ниже:";
            bugTTmp.fontSize = 22;
            bugTTmp.fontStyle = FontStyles.Bold;
            bugTTmp.alignment = TextAlignmentOptions.TopLeft;
            bugTTmp.color = Color.white;

            GameObject bugLines = new GameObject("BugLinesParent");
            bugLines.transform.SetParent(bugCont.transform, false);
            var bugLinesRect = bugLines.AddComponent<RectTransform>();
            bugLinesRect.anchorMin = new Vector2(0f, 0f);
            bugLinesRect.anchorMax = new Vector2(1f, 0.82f);
            bugLinesRect.sizeDelta = Vector2.zero;
            var bugLayout = bugLines.AddComponent<VerticalLayoutGroup>();
            bugLayout.spacing = 3;
            bugLayout.childControlHeight = true;
            bugLayout.childControlWidth = true;
            bugLayout.childForceExpandHeight = false;

            // 7.3 Feedback Panel
            GameObject feedbackObj = new GameObject("FeedbackPanel");
            feedbackObj.transform.SetParent(windowObj.transform, false);
            var feedbackRect = feedbackObj.AddComponent<RectTransform>();
            feedbackRect.anchorMin = new Vector2(0.51f, 0.14f);
            feedbackRect.anchorMax = new Vector2(0.96f, 0.25f);
            feedbackRect.sizeDelta = Vector2.zero;

            var feedbackBg = feedbackObj.AddComponent<Image>();
            feedbackBg.color = new Color(0.12f, 0.45f, 0.2f, 0.95f);
            ApplyRoundedStyle(feedbackBg, roundedSprite, new Color(1f, 1f, 1f, 0.2f), 1.5f);

            GameObject feedbackTextObj = new GameObject("FeedbackText");
            feedbackTextObj.transform.SetParent(feedbackObj.transform, false);
            var fbTextRect = feedbackTextObj.AddComponent<RectTransform>();
            fbTextRect.anchorMin = Vector2.zero;
            fbTextRect.anchorMax = Vector2.one;
            fbTextRect.offsetMin = new Vector2(18, 8);
            fbTextRect.offsetMax = new Vector2(-18, -8);
            var fbTmp = feedbackTextObj.AddComponent<TextMeshProUGUI>();
            fbTmp.text = "Пояснение ответа...";
            fbTmp.fontSize = 20;
            fbTmp.alignment = TextAlignmentOptions.MidlineLeft;
            fbTmp.color = Color.white;

            // 7.4 Action Buttons (Bottom Bar)
            // Close Button
            GameObject closeBtnObj = new GameObject("CloseButton");
            closeBtnObj.transform.SetParent(windowObj.transform, false);
            var closeBtnRect = closeBtnObj.AddComponent<RectTransform>();
            closeBtnRect.anchorMin = new Vector2(0.04f, 0.04f);
            closeBtnRect.anchorMax = new Vector2(0.24f, 0.11f);
            closeBtnRect.sizeDelta = Vector2.zero;

            var closeBtnImg = closeBtnObj.AddComponent<Image>();
            closeBtnImg.color = new Color(0.25f, 0.28f, 0.35f, 1f);
            ApplyRoundedStyle(closeBtnImg, roundedSprite, new Color(0.45f, 0.52f, 0.65f, 0.6f), 1.5f);
            var closeBtn = closeBtnObj.AddComponent<Button>();

            GameObject closeTextObj = new GameObject("Text");
            closeTextObj.transform.SetParent(closeBtnObj.transform, false);
            var closeTextRect = closeTextObj.AddComponent<RectTransform>();
            closeTextRect.anchorMin = Vector2.zero;
            closeTextRect.anchorMax = Vector2.one;
            var closeTmp = closeTextObj.AddComponent<TextMeshProUGUI>();
            closeTmp.text = "Закрыть (Esc)";
            closeTmp.fontSize = 21;
            closeTmp.alignment = TextAlignmentOptions.Center;
            closeTmp.color = Color.white;
            closeTmp.raycastTarget = false;

            // Complete Lesson Button
            GameObject compBtnObj = new GameObject("CompleteLessonButton");
            compBtnObj.transform.SetParent(windowObj.transform, false);
            var compBtnRect = compBtnObj.AddComponent<RectTransform>();
            compBtnRect.anchorMin = new Vector2(0.68f, 0.04f);
            compBtnRect.anchorMax = new Vector2(0.96f, 0.11f);
            compBtnRect.sizeDelta = Vector2.zero;

            var compBtnImg = compBtnObj.AddComponent<Image>();
            compBtnImg.color = new Color(0.15f, 0.65f, 0.35f, 1f);
            ApplyRoundedStyle(compBtnImg, roundedSprite, new Color(0.35f, 0.90f, 0.55f, 0.6f), 1.5f);
            var compBtn = compBtnObj.AddComponent<Button>();

            GameObject compTextObj = new GameObject("Text");
            compTextObj.transform.SetParent(compBtnObj.transform, false);
            var compTextRect = compTextObj.AddComponent<RectTransform>();
            compTextRect.anchorMin = Vector2.zero;
            compTextRect.anchorMax = Vector2.one;
            var compTmp = compTextObj.AddComponent<TextMeshProUGUI>();
            compTmp.text = "Завершить урок";
            compTmp.fontSize = 21;
            compTmp.fontStyle = FontStyles.Bold;
            compTmp.alignment = TextAlignmentOptions.Center;
            compTmp.color = Color.white;
            compTmp.raycastTarget = false;

            // 7.5 HUD Reset Progress Button (Top-left below HUDPanel)
            Transform existingReset = canvasObj.transform.Find("HUDResetButton");
            if (existingReset != null) Object.DestroyImmediate(existingReset.gameObject);

            GameObject resetBtnObj = new GameObject("HUDResetButton");
            resetBtnObj.transform.SetParent(canvasObj.transform, false);
            var resetRect = resetBtnObj.AddComponent<RectTransform>();
            resetRect.anchorMin = new Vector2(0.02f, 0.855f);
            resetRect.anchorMax = new Vector2(0.16f, 0.90f);
            resetRect.sizeDelta = Vector2.zero;

            var resetImg = resetBtnObj.AddComponent<Image>();
            resetImg.color = new Color(0.20f, 0.24f, 0.32f, 0.88f);
            ApplyRoundedStyle(resetImg, roundedSprite, new Color(0.35f, 0.45f, 0.60f, 0.6f), 1.2f);
            var resetBtn = resetBtnObj.AddComponent<Button>();

            GameObject resetTextObj = new GameObject("Text");
            resetTextObj.transform.SetParent(resetBtnObj.transform, false);
            var resetTextRect = resetTextObj.AddComponent<RectTransform>();
            resetTextRect.anchorMin = Vector2.zero;
            resetTextRect.anchorMax = Vector2.one;
            var resetTmp = resetTextObj.AddComponent<TextMeshProUGUI>();
            resetTmp.text = "Сброс прогресса";
            resetTmp.fontSize = 16;
            resetTmp.alignment = TextAlignmentOptions.Center;
            resetTmp.color = new Color(0.85f, 0.9f, 1f, 1f);
            resetTmp.raycastTarget = false;

            // 8. Victory Panel (Shown after completing Level 10)
            Transform existingVictory = canvasObj.transform.Find("VictoryPanel");
            if (existingVictory != null) Object.DestroyImmediate(existingVictory.gameObject);

            GameObject victoryObj = new GameObject("VictoryPanel");
            victoryObj.transform.SetParent(canvasObj.transform, false);
            var vicRect = victoryObj.AddComponent<RectTransform>();
            vicRect.anchorMin = new Vector2(0.5f, 0.5f);
            vicRect.anchorMax = new Vector2(0.5f, 0.5f);
            vicRect.pivot = new Vector2(0.5f, 0.5f);
            vicRect.sizeDelta = new Vector2(820, 480);

            var vicBg = victoryObj.AddComponent<Image>();
            vicBg.color = new Color(0.08f, 0.12f, 0.18f, 0.98f);
            ApplyRoundedStyle(vicBg, roundedSprite, new Color(0.28f, 0.88f, 0.55f, 0.75f), 2.5f);

            GameObject vicTitleObj = new GameObject("VictoryTitle");
            vicTitleObj.transform.SetParent(victoryObj.transform, false);
            var vicTitleRect = vicTitleObj.AddComponent<RectTransform>();
            vicTitleRect.anchorMin = new Vector2(0.06f, 0.74f);
            vicTitleRect.anchorMax = new Vector2(0.94f, 0.92f);
            vicTitleRect.sizeDelta = Vector2.zero;
            var vicTitleTmp = vicTitleObj.AddComponent<TextMeshProUGUI>();
            vicTitleTmp.text = "ПОЗДРАВЛЯЕМ! КУРС C++ ПРОЙДЕН!";
            vicTitleTmp.fontSize = 34;
            vicTitleTmp.fontStyle = FontStyles.Bold;
            vicTitleTmp.alignment = TextAlignmentOptions.Center;
            vicTitleTmp.color = new Color(0.3f, 0.95f, 0.55f, 1f);

            GameObject vicBodyObj = new GameObject("VictoryBody");
            vicBodyObj.transform.SetParent(victoryObj.transform, false);
            var vicBodyRect = vicBodyObj.AddComponent<RectTransform>();
            vicBodyRect.anchorMin = new Vector2(0.08f, 0.28f);
            vicBodyRect.anchorMax = new Vector2(0.92f, 0.72f);
            vicBodyRect.sizeDelta = Vector2.zero;
            var vicBodyTmp = vicBodyObj.AddComponent<TextMeshProUGUI>();
            vicBodyTmp.text =
                "Вы успешно прошли все 10 домиков Деревни программистов (10 / 10)!\n\n" +
                "Освоенные темы: функция main(), типы данных, потоки cin/cout, ветвления if/else, " +
                "циклы for, массивы, строки std::string, функции, указатели и динамическая память.\n\n" +
                "Присвоен ранг: C++ Junior Coder!";
            vicBodyTmp.fontSize = 22;
            vicBodyTmp.lineSpacing = 4f;
            vicBodyTmp.alignment = TextAlignmentOptions.Center;
            vicBodyTmp.color = Color.white;

            // Victory Buttons
            GameObject vicRestartObj = new GameObject("RestartButton");
            vicRestartObj.transform.SetParent(victoryObj.transform, false);
            var vicResRect = vicRestartObj.AddComponent<RectTransform>();
            vicResRect.anchorMin = new Vector2(0.08f, 0.08f);
            vicResRect.anchorMax = new Vector2(0.46f, 0.22f);
            vicResRect.sizeDelta = Vector2.zero;
            var vicResImg = vicRestartObj.AddComponent<Image>();
            vicResImg.color = new Color(0.25f, 0.45f, 0.78f, 1f);
            ApplyRoundedStyle(vicResImg, roundedSprite, new Color(0.45f, 0.70f, 1f, 0.6f), 1.5f);
            var vicRestartBtn = vicRestartObj.AddComponent<Button>();

            GameObject vicResTxtObj = new GameObject("Text");
            vicResTxtObj.transform.SetParent(vicRestartObj.transform, false);
            var vicResTxtRect = vicResTxtObj.AddComponent<RectTransform>();
            vicResTxtRect.anchorMin = Vector2.zero;
            vicResTxtRect.anchorMax = Vector2.one;
            var vicResTmp = vicResTxtObj.AddComponent<TextMeshProUGUI>();
            vicResTmp.text = "Пройти курс заново";
            vicResTmp.fontSize = 22;
            vicResTmp.fontStyle = FontStyles.Bold;
            vicResTmp.alignment = TextAlignmentOptions.Center;
            vicResTmp.color = Color.white;
            vicResTmp.raycastTarget = false;

            GameObject vicContObj = new GameObject("ContinueButton");
            vicContObj.transform.SetParent(victoryObj.transform, false);
            var vicContRect = vicContObj.AddComponent<RectTransform>();
            vicContRect.anchorMin = new Vector2(0.54f, 0.08f);
            vicContRect.anchorMax = new Vector2(0.92f, 0.22f);
            vicContRect.sizeDelta = Vector2.zero;
            var vicContImg = vicContObj.AddComponent<Image>();
            vicContImg.color = new Color(0.18f, 0.65f, 0.35f, 1f);
            ApplyRoundedStyle(vicContImg, roundedSprite, new Color(0.35f, 0.90f, 0.55f, 0.6f), 1.5f);
            var vicContBtn = vicContObj.AddComponent<Button>();

            GameObject vicContTxtObj = new GameObject("Text");
            vicContTxtObj.transform.SetParent(vicContObj.transform, false);
            var vicContTxtRect = vicContTxtObj.AddComponent<RectTransform>();
            vicContTxtRect.anchorMin = Vector2.zero;
            vicContTxtRect.anchorMax = Vector2.one;
            var vicContTmp = vicContTxtObj.AddComponent<TextMeshProUGUI>();
            vicContTmp.text = "Продолжить прогулку";
            vicContTmp.fontSize = 22;
            vicContTmp.fontStyle = FontStyles.Bold;
            vicContTmp.alignment = TextAlignmentOptions.Center;
            vicContTmp.color = Color.white;
            vicContTmp.raycastTarget = false;

            // Bind Serialized References
            SerializedObject so = new SerializedObject(lessonUI);
            so.FindProperty("roundedSprite").objectReferenceValue = roundedSprite;
            so.FindProperty("windowPanel").objectReferenceValue = windowObj;
            so.FindProperty("promptPanel").objectReferenceValue = promptObj;
            so.FindProperty("promptBackground").objectReferenceValue = promptBg;
            so.FindProperty("promptAccentBar").objectReferenceValue = accentImg;
            so.FindProperty("quizContainer").objectReferenceValue = quizCont;
            so.FindProperty("bugContainer").objectReferenceValue = bugCont;
            so.FindProperty("feedbackPanel").objectReferenceValue = feedbackObj;
            so.FindProperty("victoryPanel").objectReferenceValue = victoryObj;

            so.FindProperty("titleText").objectReferenceValue = titleTmp;
            so.FindProperty("theoryText").objectReferenceValue = theoryTmp;
            so.FindProperty("promptText").objectReferenceValue = promptTmp;
            so.FindProperty("quizQuestionText").objectReferenceValue = quizQTmp;
            so.FindProperty("bugTaskText").objectReferenceValue = bugTTmp;
            so.FindProperty("feedbackText").objectReferenceValue = fbTmp;

            so.FindProperty("quizOptionsParent").objectReferenceValue = quizOpts.transform;
            so.FindProperty("bugLinesParent").objectReferenceValue = bugLines.transform;
            so.FindProperty("closeButton").objectReferenceValue = closeBtn;
            so.FindProperty("completeLessonButton").objectReferenceValue = compBtn;
            so.FindProperty("victoryContinueButton").objectReferenceValue = vicContBtn;
            so.FindProperty("victoryRestartButton").objectReferenceValue = vicRestartBtn;
            so.FindProperty("hudResetButton").objectReferenceValue = resetBtn;
            so.FindProperty("feedbackBackground").objectReferenceValue = feedbackBg;
            so.FindProperty("hudProgressText").objectReferenceValue = hudTmp;
            so.ApplyModifiedProperties();

            // Set default active states
            windowObj.SetActive(false);
            promptObj.SetActive(false);
            feedbackObj.SetActive(false);
            victoryObj.SetActive(false);

            Selection.activeGameObject = canvasObj;
            EditorUtility.SetDirty(canvasObj);

            Debug.Log("[Jois] Canvas с UI Урока, HUD, кнопкой сброса, AudioManager и экраном победы создан!");
        }

        private static void EnsureFolder(string parent, string folderName)
        {
            string full = $"{parent}/{folderName}";
            if (!AssetDatabase.IsValidFolder(full))
            {
                AssetDatabase.CreateFolder(parent, folderName);
            }
        }

        private static Material GetOrCreateMaterial(string assetPath, Color color, bool emissive = false)
        {
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(assetPath);
            if (mat == null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Lit");
                if (shader == null) shader = Shader.Find("Standard");
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, assetPath);
            }

            mat.color = color;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.2f);
            if (emissive && mat.HasProperty("_EmissionColor"))
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", color * 1.5f);
            }
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Mesh GetOrCreateGableRoofMesh(string assetPath)
        {
            Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(assetPath);
            bool isNew = mesh == null;
            if (isNew)
            {
                mesh = new Mesh { name = "GableRoof" };
            }
            else
            {
                mesh.Clear();
            }

            // Front-gabled pitched roof with overhang (ridge along Z)
            Vector3 fl = new Vector3(-0.58f, 0f, 0.58f);
            Vector3 fr = new Vector3(0.58f, 0f, 0.58f);
            Vector3 bl = new Vector3(-0.58f, 0f, -0.58f);
            Vector3 br = new Vector3(0.58f, 0f, -0.58f);
            Vector3 ft = new Vector3(0f, 0.55f, 0.58f);
            Vector3 bt = new Vector3(0f, 0.55f, -0.58f);

            // Outward-facing clockwise winding in Unity left-handed coordinates
            Vector3[] verts = new Vector3[]
            {
                // Front gable (+Z)
                fr, ft, fl,
                // Back gable (-Z)
                bl, bt, br,
                // Left slope (-X, +Y)
                fl, ft, bt, bl,
                // Right slope (+X, +Y)
                br, bt, ft, fr,
                // Bottom (-Y)
                bl, br, fr, fl
            };

            int[] tris = new int[]
            {
                // Front
                0, 1, 2,
                // Back
                3, 4, 5,
                // Left slope
                6, 7, 8,  6, 8, 9,
                // Right slope
                10, 11, 12,  10, 12, 13,
                // Bottom
                14, 15, 16,  14, 16, 17
            };

            mesh.vertices = verts;
            mesh.triangles = tris;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();

            if (isNew) AssetDatabase.CreateAsset(mesh, assetPath);
            else EditorUtility.SetDirty(mesh);
            return mesh;
        }

        private static Mesh GetOrCreateDiamondMesh(string assetPath)
        {
            Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(assetPath);
            bool isNew = mesh == null;
            if (isNew)
            {
                mesh = new Mesh { name = "DiamondBeacon" };
            }
            else
            {
                mesh.Clear();
            }

            Vector3 top = new Vector3(0f, 1f, 0f);
            Vector3 bot = new Vector3(0f, -1f, 0f);
            Vector3 p0 = new Vector3(0f, 0f, 1f);
            Vector3 p1 = new Vector3(1f, 0f, 0f);
            Vector3 p2 = new Vector3(0f, 0f, -1f);
            Vector3 p3 = new Vector3(-1f, 0f, 0f);

            // Outward-facing clockwise winding
            Vector3[] verts = new Vector3[]
            {
                top, p0, p1,
                top, p1, p2,
                top, p2, p3,
                top, p3, p0,
                bot, p1, p0,
                bot, p2, p1,
                bot, p3, p2,
                bot, p0, p3
            };

            int[] tris = new int[24];
            for (int i = 0; i < 24; i++) tris[i] = i;

            mesh.vertices = verts;
            mesh.triangles = tris;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();

            if (isNew) AssetDatabase.CreateAsset(mesh, assetPath);
            else EditorUtility.SetDirty(mesh);
            return mesh;
        }

        private static Mesh GetOrCreateConeMesh(string assetPath)
        {
            Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(assetPath);
            bool isNew = mesh == null;
            if (isNew)
            {
                mesh = new Mesh { name = "PineCone" };
            }
            else
            {
                mesh.Clear();
            }

            int segments = 10;
            Vector3 apex = new Vector3(0f, 1f, 0f);
            Vector3 baseCenter = Vector3.zero;

            var verts = new System.Collections.Generic.List<Vector3>();
            var tris = new System.Collections.Generic.List<int>();

            for (int i = 0; i < segments; i++)
            {
                float a0 = (i / (float)segments) * Mathf.PI * 2f;
                float a1 = ((i + 1) / (float)segments) * Mathf.PI * 2f;
                Vector3 p0 = new Vector3(Mathf.Cos(a0) * 0.5f, 0f, Mathf.Sin(a0) * 0.5f);
                Vector3 p1 = new Vector3(Mathf.Cos(a1) * 0.5f, 0f, Mathf.Sin(a1) * 0.5f);

                // Side triangle (outward normal)
                int idx = verts.Count;
                verts.Add(p0);
                verts.Add(apex);
                verts.Add(p1);
                tris.Add(idx); tris.Add(idx + 1); tris.Add(idx + 2);

                // Bottom triangle (downward normal)
                int bIdx = verts.Count;
                verts.Add(baseCenter);
                verts.Add(p1);
                verts.Add(p0);
                tris.Add(bIdx); tris.Add(bIdx + 1); tris.Add(bIdx + 2);
            }

            mesh.SetVertices(verts);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();

            if (isNew) AssetDatabase.CreateAsset(mesh, assetPath);
            else EditorUtility.SetDirty(mesh);
            return mesh;
        }

        private static Mesh GetOrCreateGrassTuftMesh(string assetPath)
        {
            Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(assetPath);
            bool isNew = mesh == null;
            if (isNew)
            {
                mesh = new Mesh { name = "GrassTuft" };
            }
            else
            {
                mesh.Clear();
            }

            var verts = new System.Collections.Generic.List<Vector3>();
            var tris = new System.Collections.Generic.List<int>();

            // 5 outward-leaning double-sided grass blades in a natural tuft
            int bladeCount = 5;
            for (int b = 0; b < bladeCount; b++)
            {
                float angle = (b / (float)bladeCount) * Mathf.PI * 2f + 0.3f;
                Vector3 dir = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                Vector3 side = new Vector3(-dir.z, 0f, dir.x);

                float height = 0.42f + (b % 3) * 0.12f;
                float lean = 0.18f + (b % 2) * 0.08f;
                float halfW = 0.055f;

                Vector3 root = dir * 0.05f;
                Vector3 left = root - side * halfW;
                Vector3 right = root + side * halfW;
                Vector3 tip = root + dir * lean + Vector3.up * height;

                // Front side
                int i0 = verts.Count;
                verts.Add(left); verts.Add(tip); verts.Add(right);
                tris.Add(i0); tris.Add(i0 + 1); tris.Add(i0 + 2);

                // Back side (visible from all 360 angles)
                int i1 = verts.Count;
                verts.Add(right); verts.Add(tip); verts.Add(left);
                tris.Add(i1); tris.Add(i1 + 1); tris.Add(i1 + 2);
            }

            mesh.SetVertices(verts);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();

            if (isNew) AssetDatabase.CreateAsset(mesh, assetPath);
            else EditorUtility.SetDirty(mesh);
            return mesh;
        }

        private static Texture2D GetOrCreateGrassTexture(string pngPath)
        {
            if (!System.IO.File.Exists(pngPath))
            {
                int size = 128;
                Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, true);
                var rng = new System.Random(42);
                Color baseCol = new Color(0.24f, 0.48f, 0.22f);

                for (int y = 0; y < size; y++)
                {
                    for (int x = 0; x < size; x++)
                    {
                        float n = (float)(rng.NextDouble() * 0.14 - 0.07);
                        float blade = ((x * 7 + y * 13) % 19 == 0) ? 0.06f : 0f;
                        Color c = new Color(
                            Mathf.Clamp01(baseCol.r + n * 0.7f + blade * 0.4f),
                            Mathf.Clamp01(baseCol.g + n + blade),
                            Mathf.Clamp01(baseCol.b + n * 0.5f),
                            1f);
                        tex.SetPixel(x, y, c);
                    }
                }
                tex.Apply();
                System.IO.File.WriteAllBytes(pngPath, tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
                AssetDatabase.ImportAsset(pngPath, ImportAssetOptions.ForceUpdate);
            }

            return AssetDatabase.LoadAssetAtPath<Texture2D>(pngPath);
        }

        private static void SpawnLampPost(Transform parent, string name, Vector3 pos, Mesh coneMesh, Material ironMat, Material stoneMat, Material glassMat)
        {
            GameObject lamp = new GameObject(name);
            lamp.transform.SetParent(parent, false);
            lamp.transform.position = pos;

            // Stone base pedestal
            GameObject basePedestal = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            basePedestal.name = "Base";
            basePedestal.transform.SetParent(lamp.transform, false);
            basePedestal.transform.localPosition = new Vector3(0f, 0.18f, 0f);
            basePedestal.transform.localScale = new Vector3(0.45f, 0.18f, 0.45f);
            basePedestal.GetComponent<Renderer>().sharedMaterial = stoneMat;

            // Iron pole
            GameObject pole = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            pole.name = "Pole";
            pole.transform.SetParent(lamp.transform, false);
            pole.transform.localPosition = new Vector3(0f, 1.85f, 0f);
            pole.transform.localScale = new Vector3(0.14f, 1.65f, 0.14f);
            pole.GetComponent<Renderer>().sharedMaterial = ironMat;

            // Decorative collar ring
            GameObject collar = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            collar.name = "Collar";
            collar.transform.SetParent(lamp.transform, false);
            collar.transform.localPosition = new Vector3(0f, 3.35f, 0f);
            collar.transform.localScale = new Vector3(0.28f, 0.06f, 0.28f);
            collar.GetComponent<Renderer>().sharedMaterial = ironMat;
            Object.DestroyImmediate(collar.GetComponent<Collider>());

            // Lantern bottom housing plate
            GameObject housingBase = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            housingBase.name = "LanternBase";
            housingBase.transform.SetParent(lamp.transform, false);
            housingBase.transform.localPosition = new Vector3(0f, 3.50f, 0f);
            housingBase.transform.localScale = new Vector3(0.42f, 0.05f, 0.42f);
            housingBase.GetComponent<Renderer>().sharedMaterial = ironMat;
            Object.DestroyImmediate(housingBase.GetComponent<Collider>());

            // Glowing glass lantern core (round cylinder)
            GameObject lanternCore = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            lanternCore.name = "LanternGlass";
            lanternCore.transform.SetParent(lamp.transform, false);
            lanternCore.transform.localPosition = new Vector3(0f, 3.74f, 0f);
            lanternCore.transform.localScale = new Vector3(0.32f, 0.21f, 0.32f);
            lanternCore.GetComponent<Renderer>().sharedMaterial = glassMat;
            Object.DestroyImmediate(lanternCore.GetComponent<Collider>());

            // 4 thin iron cage struts around glass
            for (int c = 0; c < 4; c++)
            {
                float a = (c * 90f + 45f) * Mathf.Deg2Rad;
                GameObject strut = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                strut.name = $"Strut_{c}";
                strut.transform.SetParent(lamp.transform, false);
                strut.transform.localPosition = new Vector3(Mathf.Cos(a) * 0.17f, 3.74f, Mathf.Sin(a) * 0.17f);
                strut.transform.localScale = new Vector3(0.03f, 0.22f, 0.03f);
                strut.GetComponent<Renderer>().sharedMaterial = ironMat;
                Object.DestroyImmediate(strut.GetComponent<Collider>());
            }

            // Pointed cone cap on top of lantern
            GameObject cap = new GameObject("LanternCap");
            cap.transform.SetParent(lamp.transform, false);
            cap.transform.localPosition = new Vector3(0f, 3.94f, 0f);
            cap.transform.localScale = new Vector3(0.56f, 0.26f, 0.56f);
            cap.AddComponent<MeshFilter>().sharedMesh = coneMesh;
            cap.AddComponent<MeshRenderer>().sharedMaterial = ironMat;

            // Finial knob
            GameObject finial = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            finial.name = "Finial";
            finial.transform.SetParent(lamp.transform, false);
            finial.transform.localPosition = new Vector3(0f, 4.22f, 0f);
            finial.transform.localScale = new Vector3(0.10f, 0.10f, 0.10f);
            finial.GetComponent<Renderer>().sharedMaterial = ironMat;
            Object.DestroyImmediate(finial.GetComponent<Collider>());

            // Warm point light
            GameObject lightObj = new GameObject("WarmLight");
            lightObj.transform.SetParent(lamp.transform, false);
            lightObj.transform.localPosition = new Vector3(0f, 3.75f, 0f);
            var pointLight = lightObj.AddComponent<Light>();
            pointLight.type = LightType.Point;
            pointLight.color = new Color(1f, 0.85f, 0.55f);
            pointLight.range = 10f;
            pointLight.intensity = 2.0f;
        }

        private static float DistanceToSegmentXZ(Vector3 p, Vector3 a, Vector3 b)
        {
            Vector2 p2 = new Vector2(p.x, p.z);
            Vector2 a2 = new Vector2(a.x, a.z);
            Vector2 b2 = new Vector2(b.x, b.z);
            Vector2 ab = b2 - a2;
            float lenSq = ab.sqrMagnitude;
            if (lenSq < 0.0001f) return Vector2.Distance(p2, a2);
            float t = Mathf.Clamp01(Vector2.Dot(p2 - a2, ab) / lenSq);
            return Vector2.Distance(p2, a2 + t * ab);
        }

        private static Material GetOrCreateSkyboxMaterial(string assetPath)
        {
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(assetPath);
            if (mat == null)
            {
                Shader skyShader = Shader.Find("Skybox/Procedural");
                if (skyShader == null) return null;
                mat = new Material(skyShader);
                AssetDatabase.CreateAsset(mat, assetPath);
            }

            if (mat.HasProperty("_SkyTint")) mat.SetColor("_SkyTint", new Color(0.28f, 0.56f, 0.92f));
            if (mat.HasProperty("_GroundColor")) mat.SetColor("_GroundColor", new Color(0.32f, 0.45f, 0.28f));
            if (mat.HasProperty("_AtmosphereThickness")) mat.SetFloat("_AtmosphereThickness", 0.95f);
            if (mat.HasProperty("_SunSize")) mat.SetFloat("_SunSize", 0.045f);
            if (mat.HasProperty("_Exposure")) mat.SetFloat("_Exposure", 1.15f);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static void SpawnLeafyTree(Transform parent, Vector3 pos, float scale, Material trunkMat, Material leavesMat)
        {
            GameObject tree = new GameObject("LeafyTree");
            tree.transform.SetParent(parent, false);
            tree.transform.position = pos;

            GameObject trunk = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            trunk.name = "Trunk";
            trunk.transform.SetParent(tree.transform, false);
            trunk.transform.localPosition = new Vector3(0f, 1.4f * scale, 0f);
            trunk.transform.localScale = new Vector3(0.5f * scale, 1.4f * scale, 0.5f * scale);
            trunk.GetComponent<Renderer>().sharedMaterial = trunkMat;

            Vector3[] crownOffsets = new Vector3[]
            {
                new Vector3(0f, 3.6f, 0f),
                new Vector3(0.75f, 3.1f, 0.45f),
                new Vector3(-0.7f, 3.0f, -0.4f)
            };
            float[] crownScales = new float[] { 2.8f, 2.0f, 2.1f };

            for (int c = 0; c < crownOffsets.Length; c++)
            {
                GameObject crown = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                crown.name = $"Crown_{c}";
                crown.transform.SetParent(tree.transform, false);
                crown.transform.localPosition = crownOffsets[c] * scale;
                float s = crownScales[c] * scale;
                crown.transform.localScale = new Vector3(s, s * 0.9f, s);
                crown.GetComponent<Renderer>().sharedMaterial = leavesMat;
                Object.DestroyImmediate(crown.GetComponent<Collider>());
            }
        }

        private static void SpawnPineTree(Transform parent, Vector3 pos, float scale, Mesh coneMesh, Material trunkMat, Material pineMat)
        {
            GameObject tree = new GameObject("PineTree");
            tree.transform.SetParent(parent, false);
            tree.transform.position = pos;

            GameObject trunk = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            trunk.name = "Trunk";
            trunk.transform.SetParent(tree.transform, false);
            trunk.transform.localPosition = new Vector3(0f, 1.2f * scale, 0f);
            trunk.transform.localScale = new Vector3(0.42f * scale, 1.2f * scale, 0.42f * scale);
            trunk.GetComponent<Renderer>().sharedMaterial = trunkMat;

            for (int tier = 0; tier < 3; tier++)
            {
                GameObject cone = new GameObject($"PineTier_{tier}");
                cone.transform.SetParent(tree.transform, false);
                cone.transform.localPosition = new Vector3(0f, (1.6f + tier * 1.25f) * scale, 0f);
                float width = (3.4f - tier * 0.85f) * scale;
                float height = (2.4f - tier * 0.25f) * scale;
                cone.transform.localScale = new Vector3(width, height, width);
                cone.AddComponent<MeshFilter>().sharedMesh = coneMesh;
                cone.AddComponent<MeshRenderer>().sharedMaterial = pineMat;
            }
        }

        private static void AddFramedWindow(Transform house, string name, Vector3 localPos, Quaternion localRot, Material frameMat, Material glassMat, Material sillMat)
        {
            GameObject winRoot = new GameObject(name);
            winRoot.transform.SetParent(house, false);
            winRoot.transform.localPosition = localPos;
            winRoot.transform.localRotation = localRot;

            // Outer frame
            GameObject frame = GameObject.CreatePrimitive(PrimitiveType.Cube);
            frame.name = "Frame";
            frame.transform.SetParent(winRoot.transform, false);
            frame.transform.localScale = new Vector3(0.20f, 0.24f, 0.03f);
            frame.GetComponent<Renderer>().sharedMaterial = frameMat;
            Object.DestroyImmediate(frame.GetComponent<Collider>());

            // Glowing glass pane slightly proud of frame
            GameObject glass = GameObject.CreatePrimitive(PrimitiveType.Cube);
            glass.name = "Glass";
            glass.transform.SetParent(winRoot.transform, false);
            glass.transform.localPosition = new Vector3(0f, 0f, 0.008f);
            glass.transform.localScale = new Vector3(0.16f, 0.20f, 0.022f);
            glass.GetComponent<Renderer>().sharedMaterial = glassMat;
            Object.DestroyImmediate(glass.GetComponent<Collider>());

            // Cross mullions
            GameObject barV = GameObject.CreatePrimitive(PrimitiveType.Cube);
            barV.transform.SetParent(winRoot.transform, false);
            barV.transform.localPosition = new Vector3(0f, 0f, 0.015f);
            barV.transform.localScale = new Vector3(0.016f, 0.20f, 0.015f);
            barV.GetComponent<Renderer>().sharedMaterial = frameMat;
            Object.DestroyImmediate(barV.GetComponent<Collider>());

            GameObject barH = GameObject.CreatePrimitive(PrimitiveType.Cube);
            barH.transform.SetParent(winRoot.transform, false);
            barH.transform.localPosition = new Vector3(0f, 0f, 0.015f);
            barH.transform.localScale = new Vector3(0.16f, 0.016f, 0.015f);
            barH.GetComponent<Renderer>().sharedMaterial = frameMat;
            Object.DestroyImmediate(barH.GetComponent<Collider>());

            // Windowsill
            GameObject sill = GameObject.CreatePrimitive(PrimitiveType.Cube);
            sill.name = "Sill";
            sill.transform.SetParent(winRoot.transform, false);
            sill.transform.localPosition = new Vector3(0f, -0.125f, 0.02f);
            sill.transform.localScale = new Vector3(0.23f, 0.025f, 0.05f);
            sill.GetComponent<Renderer>().sharedMaterial = sillMat;
            Object.DestroyImmediate(sill.GetComponent<Collider>());
        }

        [MenuItem("Tools/Jois/2. Создать деревню из 10 домиков (Village Setup)", false, 2)]
        [MenuItem("Window/Jois/2. Создать деревню из 10 домиков (Village Setup)", false, 2)]
        public static void CreateVillageOfHouses()
        {
            EnsureFolder("Assets", "Data");
            EnsureFolder("Assets/Data", "Village");

            Mesh roofMesh = GetOrCreateGableRoofMesh("Assets/Data/Village/GableRoof.asset");
            Mesh diamondMesh = GetOrCreateDiamondMesh("Assets/Data/Village/DiamondBeacon.asset");
            Mesh coneMesh = GetOrCreateConeMesh("Assets/Data/Village/PineCone.asset");
            Mesh grassTuftMesh = GetOrCreateGrassTuftMesh("Assets/Data/Village/GrassTuft.asset");
            Texture2D grassTex = GetOrCreateGrassTexture("Assets/Data/Village/GrassTex.png");

            // Apply vibrant skybox & horizon fog
            Material skyMat = GetOrCreateSkyboxMaterial("Assets/Data/Village/DaySkybox.mat");
            if (skyMat != null)
            {
                RenderSettings.skybox = skyMat;
                DynamicGI.UpdateEnvironment();
            }
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogStartDistance = 65f;
            RenderSettings.fogEndDistance = 175f;
            RenderSettings.fogColor = new Color(0.70f, 0.84f, 0.95f);

            // Remove old placeholder test house if still in scene
            GameObject oldTestHouse = GameObject.Find("House_Lesson_1");
            if (oldTestHouse != null)
            {
                Undo.DestroyObjectImmediate(oldTestHouse);
            }

            // Expand and texture ground Plane so all 10 houses & forest sit on lush textured grass
            Material grassMat = GetOrCreateMaterial("Assets/Data/Village/GrassMat.mat", new Color(0.88f, 0.96f, 0.88f));
            if (grassTex != null)
            {
                grassMat.mainTexture = grassTex;
                grassMat.mainTextureScale = new Vector2(45f, 45f);
                if (grassMat.HasProperty("_BaseMap"))
                {
                    grassMat.SetTexture("_BaseMap", grassTex);
                    grassMat.SetTextureScale("_BaseMap", new Vector2(45f, 45f));
                }
                EditorUtility.SetDirty(grassMat);
            }
            GameObject groundPlane = GameObject.Find("Plane");
            if (groundPlane != null)
            {
                Undo.RecordObject(groundPlane.transform, "Expand Ground Plane");
                groundPlane.transform.localScale = new Vector3(22f, 1f, 22f);
                var planeRend = groundPlane.GetComponent<Renderer>();
                if (planeRend != null) planeRend.sharedMaterial = grassMat;
            }

            // Find or create parent
            GameObject villageParent = GameObject.Find("Village_Houses");
            if (villageParent != null)
            {
                Undo.DestroyObjectImmediate(villageParent);
            }
            villageParent = new GameObject("Village_Houses");
            Undo.RegisterCreatedObjectUndo(villageParent, "Create Village Houses");

            GameObject envParent = new GameObject("Village_Environment");
            envParent.transform.SetParent(villageParent.transform, false);

            // Shared persistent materials
            Material wallMat = GetOrCreateMaterial("Assets/Data/Village/WallMat.mat", new Color(0.93f, 0.89f, 0.80f));
            Material plinthMat = GetOrCreateMaterial("Assets/Data/Village/PlinthMat.mat", new Color(0.42f, 0.44f, 0.48f));
            Material pathMat = GetOrCreateMaterial("Assets/Data/Village/PathMat.mat", new Color(0.76f, 0.69f, 0.54f));
            Material doorMat = GetOrCreateMaterial("Assets/Data/Village/DoorMat.mat", new Color(0.36f, 0.22f, 0.13f));
            Material signBoardMat = GetOrCreateMaterial("Assets/Data/Village/SignBoardMat.mat", new Color(0.16f, 0.18f, 0.24f));
            Material windowMat = GetOrCreateMaterial("Assets/Data/Village/WindowMat.mat", new Color(1f, 0.88f, 0.48f), true);
            Material beaconMat = GetOrCreateMaterial("Assets/Data/Village/BeaconMat.mat", new Color(0.2f, 0.95f, 0.45f), true);
            Material lockMat = GetOrCreateMaterial("Assets/Data/Village/LockMat.mat", new Color(0.92f, 0.22f, 0.22f), true);
            Material trunkMat = GetOrCreateMaterial("Assets/Data/Village/TrunkMat.mat", new Color(0.38f, 0.25f, 0.14f));
            Material timberMat = GetOrCreateMaterial("Assets/Data/Village/TimberMat.mat", new Color(0.26f, 0.17f, 0.10f));
            Material brickMat = GetOrCreateMaterial("Assets/Data/Village/BrickMat.mat", new Color(0.62f, 0.28f, 0.22f));
            Material goldMat = GetOrCreateMaterial("Assets/Data/Village/GoldMat.mat", new Color(0.92f, 0.76f, 0.24f));
            Material flowerMat = GetOrCreateMaterial("Assets/Data/Village/FlowerMat.mat", new Color(0.95f, 0.42f, 0.52f));
            Material leavesMat = GetOrCreateMaterial("Assets/Data/Village/LeavesMat.mat", new Color(0.20f, 0.48f, 0.20f));
            Material pineMat = GetOrCreateMaterial("Assets/Data/Village/PineMat.mat", new Color(0.12f, 0.36f, 0.18f));
            Material hillMat = GetOrCreateMaterial("Assets/Data/Village/HillMat.mat", new Color(0.22f, 0.44f, 0.22f));
            Material rockMat = GetOrCreateMaterial("Assets/Data/Village/RockMat.mat", new Color(0.50f, 0.52f, 0.54f));
            Material lampPostMat = GetOrCreateMaterial("Assets/Data/Village/LampPostMat.mat", new Color(0.18f, 0.20f, 0.24f));
            Material grassTuftMat = GetOrCreateMaterial("Assets/Data/Village/GrassTuftMat.mat", new Color(0.28f, 0.58f, 0.22f));
            Material yellowFlowerMat = GetOrCreateMaterial("Assets/Data/Village/YellowFlowerMat.mat", new Color(0.98f, 0.84f, 0.20f));
            Material whiteFlowerMat = GetOrCreateMaterial("Assets/Data/Village/WhiteFlowerMat.mat", new Color(0.96f, 0.96f, 0.94f));

            var houseCenters = new System.Collections.Generic.List<Vector3>();
            var porchCenters = new System.Collections.Generic.List<Vector3>();

            // Central stone plaza (flat, cleanly above path height to prevent Z-fighting)
            GameObject plaza = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            plaza.name = "CentralPlaza";
            plaza.transform.SetParent(envParent.transform, false);
            plaza.transform.position = new Vector3(0f, 0.02f, 0f);
            plaza.transform.localScale = new Vector3(14f, 0.015f, 14f);
            plaza.GetComponent<Renderer>().sharedMaterial = pathMat;
            Object.DestroyImmediate(plaza.GetComponent<Collider>());

            // Setup roof colors for visual variety
            Color[] roofColors = new Color[]
            {
                new Color(0.22f, 0.48f, 0.78f), // Blue
                new Color(0.80f, 0.40f, 0.22f), // Orange
                new Color(0.28f, 0.62f, 0.36f), // Green
                new Color(0.66f, 0.26f, 0.48f), // Purple
                new Color(0.85f, 0.66f, 0.20f), // Yellow
                new Color(0.20f, 0.64f, 0.68f), // Cyan
                new Color(0.76f, 0.26f, 0.26f), // Red
                new Color(0.42f, 0.38f, 0.72f), // Indigo
                new Color(0.38f, 0.60f, 0.28f), // Lime
                new Color(0.88f, 0.76f, 0.24f)  // Gold Final
            };

            for (int i = 0; i < 10; i++)
            {
                int levelNum = i + 1;

                // Arrange large houses in a wide scenic semi-circular street
                float angle = (i - 4.5f) * 16f * Mathf.Deg2Rad;
                float radius = 44f;
                float x = Mathf.Sin(angle) * radius;
                float z = Mathf.Cos(angle) * radius - 14f;

                GameObject house = GameObject.CreatePrimitive(PrimitiveType.Cube);
                house.name = $"House_Level_{levelNum}";
                house.transform.SetParent(villageParent.transform, false);
                house.transform.position = new Vector3(x, 2.72f, z);
                house.transform.localScale = new Vector3(6.8f, 5.4f, 6.8f);
                // Keep house strictly upright, with +Z facing center (0, 2.72, 0)
                Vector3 lookDir = new Vector3(0f, 2.72f, 0f) - house.transform.position;
                house.transform.rotation = Quaternion.LookRotation(lookDir);
                house.GetComponent<Renderer>().sharedMaterial = wallMat;

                // Stone base plinth (proud of corner beams & embedded slightly below ground to prevent Z-fighting)
                GameObject plinth = GameObject.CreatePrimitive(PrimitiveType.Cube);
                plinth.name = "Plinth";
                plinth.transform.SetParent(house.transform, false);
                plinth.transform.localPosition = new Vector3(0f, -0.445f, 0f);
                plinth.transform.localScale = new Vector3(1.10f, 0.14f, 1.10f);
                plinth.GetComponent<Renderer>().sharedMaterial = plinthMat;
                Object.DestroyImmediate(plinth.GetComponent<Collider>());

                // 4 Corner Timber Beams (starts cleanly on top of Plinth)
                for (int cx = -1; cx <= 1; cx += 2)
                {
                    for (int cz = -1; cz <= 1; cz += 2)
                    {
                        GameObject beam = GameObject.CreatePrimitive(PrimitiveType.Cube);
                        beam.name = $"CornerBeam_{cx}_{cz}";
                        beam.transform.SetParent(house.transform, false);
                        beam.transform.localPosition = new Vector3(cx * 0.495f, 0.055f, cz * 0.495f);
                        beam.transform.localScale = new Vector3(0.07f, 0.87f, 0.07f);
                        beam.GetComponent<Renderer>().sharedMaterial = timberMat;
                        Object.DestroyImmediate(beam.GetComponent<Collider>());
                    }
                }

                // Upper timber eave trim under roof
                GameObject eaveTrim = GameObject.CreatePrimitive(PrimitiveType.Cube);
                eaveTrim.name = "EaveTrim";
                eaveTrim.transform.SetParent(house.transform, false);
                eaveTrim.transform.localPosition = new Vector3(0f, 0.48f, 0f);
                eaveTrim.transform.localScale = new Vector3(1.05f, 0.055f, 1.05f);
                eaveTrim.GetComponent<Renderer>().sharedMaterial = timberMat;
                Object.DestroyImmediate(eaveTrim.GetComponent<Collider>());

                // Pitched Gable Roof (fixed outward normals)
                GameObject roof = new GameObject("Roof");
                roof.transform.SetParent(house.transform, false);
                roof.transform.localPosition = new Vector3(0f, 0.5f, 0f);
                roof.AddComponent<MeshFilter>().sharedMesh = roofMesh;
                roof.AddComponent<MeshRenderer>().sharedMaterial = GetOrCreateMaterial($"Assets/Data/Village/RoofMat_{levelNum}.mat", roofColors[i]);

                // Roof Ridge Cap
                GameObject ridge = GameObject.CreatePrimitive(PrimitiveType.Cube);
                ridge.name = "RoofRidge";
                ridge.transform.SetParent(house.transform, false);
                ridge.transform.localPosition = new Vector3(0f, 1.04f, 0f);
                ridge.transform.localScale = new Vector3(0.06f, 0.06f, 1.18f);
                ridge.GetComponent<Renderer>().sharedMaterial = timberMat;
                Object.DestroyImmediate(ridge.GetComponent<Collider>());

                // Brick Chimney on roof
                GameObject chimney = GameObject.CreatePrimitive(PrimitiveType.Cube);
                chimney.name = "Chimney";
                chimney.transform.SetParent(house.transform, false);
                chimney.transform.localPosition = new Vector3(0.28f, 0.88f, -0.18f);
                chimney.transform.localScale = new Vector3(0.14f, 0.34f, 0.14f);
                chimney.GetComponent<Renderer>().sharedMaterial = brickMat;
                Object.DestroyImmediate(chimney.GetComponent<Collider>());

                GameObject chimneyCap = GameObject.CreatePrimitive(PrimitiveType.Cube);
                chimneyCap.name = "ChimneyCap";
                chimneyCap.transform.SetParent(chimney.transform, false);
                chimneyCap.transform.localPosition = new Vector3(0f, 0.54f, 0f);
                chimneyCap.transform.localScale = new Vector3(1.22f, 0.14f, 1.22f);
                chimneyCap.GetComponent<Renderer>().sharedMaterial = plinthMat;
                Object.DestroyImmediate(chimneyCap.GetComponent<Collider>());

                // Door Frame + Door + Handle (+Z front face)
                GameObject doorFrame = GameObject.CreatePrimitive(PrimitiveType.Cube);
                doorFrame.name = "DoorFrame";
                doorFrame.transform.SetParent(house.transform, false);
                doorFrame.transform.localPosition = new Vector3(0f, -0.21f, 0.502f);
                doorFrame.transform.localScale = new Vector3(0.30f, 0.55f, 0.03f);
                doorFrame.GetComponent<Renderer>().sharedMaterial = timberMat;
                Object.DestroyImmediate(doorFrame.GetComponent<Collider>());

                GameObject door = GameObject.CreatePrimitive(PrimitiveType.Cube);
                door.name = "Door";
                door.transform.SetParent(house.transform, false);
                door.transform.localPosition = new Vector3(0f, -0.22f, 0.510f);
                door.transform.localScale = new Vector3(0.24f, 0.51f, 0.035f);
                door.GetComponent<Renderer>().sharedMaterial = doorMat;
                Object.DestroyImmediate(door.GetComponent<Collider>());

                GameObject handle = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                handle.name = "DoorHandle";
                handle.transform.SetParent(house.transform, false);
                handle.transform.localPosition = new Vector3(0.08f, -0.23f, 0.532f);
                handle.transform.localScale = new Vector3(0.025f, 0.025f, 0.025f);
                handle.GetComponent<Renderer>().sharedMaterial = goldMat;
                Object.DestroyImmediate(handle.GetComponent<Collider>());

                // Porch step & Porch Canopy with 2 pillars
                GameObject step = GameObject.CreatePrimitive(PrimitiveType.Cube);
                step.name = "PorchStep";
                step.transform.SetParent(house.transform, false);
                step.transform.localPosition = new Vector3(0f, -0.46f, 0.59f);
                step.transform.localScale = new Vector3(0.40f, 0.10f, 0.20f);
                step.GetComponent<Renderer>().sharedMaterial = plinthMat;
                Object.DestroyImmediate(step.GetComponent<Collider>());

                GameObject canopy = GameObject.CreatePrimitive(PrimitiveType.Cube);
                canopy.name = "PorchCanopy";
                canopy.transform.SetParent(house.transform, false);
                canopy.transform.localPosition = new Vector3(0f, 0.11f, 0.59f);
                canopy.transform.localRotation = Quaternion.Euler(12f, 0f, 0f);
                canopy.transform.localScale = new Vector3(0.38f, 0.035f, 0.22f);
                canopy.GetComponent<Renderer>().sharedMaterial = timberMat;
                Object.DestroyImmediate(canopy.GetComponent<Collider>());

                for (int px = -1; px <= 1; px += 2)
                {
                    GameObject post = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                    post.name = "PorchPost";
                    post.transform.SetParent(house.transform, false);
                    post.transform.localPosition = new Vector3(px * 0.16f, -0.17f, 0.65f);
                    post.transform.localScale = new Vector3(0.028f, 0.27f, 0.028f);
                    post.GetComponent<Renderer>().sharedMaterial = timberMat;
                    Object.DestroyImmediate(post.GetComponent<Collider>());
                }

                // Detailed Front Windows + Flower Boxes
                for (int w = -1; w <= 1; w += 2)
                {
                    AddFramedWindow(house.transform, w < 0 ? "Window_Front_L" : "Window_Front_R",
                        new Vector3(w * 0.31f, 0.04f, 0.505f), Quaternion.identity, timberMat, windowMat, plinthMat);

                    // Flower box below window
                    GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    box.name = "FlowerBox";
                    box.transform.SetParent(house.transform, false);
                    box.transform.localPosition = new Vector3(w * 0.31f, -0.14f, 0.535f);
                    box.transform.localScale = new Vector3(0.20f, 0.06f, 0.065f);
                    box.GetComponent<Renderer>().sharedMaterial = doorMat;
                    Object.DestroyImmediate(box.GetComponent<Collider>());

                    GameObject greenery = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    greenery.name = "Flowers";
                    greenery.transform.SetParent(house.transform, false);
                    greenery.transform.localPosition = new Vector3(w * 0.31f, -0.095f, 0.535f);
                    greenery.transform.localScale = new Vector3(0.18f, 0.065f, 0.06f);
                    greenery.GetComponent<Renderer>().sharedMaterial = (w < 0) ? leavesMat : flowerMat;
                    Object.DestroyImmediate(greenery.GetComponent<Collider>());
                }

                // Side Windows (Left & Right walls so houses look alive from every angle!)
                for (int side = -1; side <= 1; side += 2)
                {
                    Quaternion sideRot = Quaternion.Euler(0f, side < 0 ? 90f : -90f, 0f);
                    AddFramedWindow(house.transform, $"Window_Side_{side}_1",
                        new Vector3(side * 0.505f, 0.04f, 0.20f), sideRot, timberMat, windowMat, plinthMat);
                    AddFramedWindow(house.transform, $"Window_Side_{side}_2",
                        new Vector3(side * 0.505f, 0.04f, -0.20f), sideRot, timberMat, windowMat, plinthMat);
                }

                // Signboard background plaque above door
                GameObject signBg = GameObject.CreatePrimitive(PrimitiveType.Cube);
                signBg.name = "SignBoard";
                signBg.transform.SetParent(house.transform, false);
                signBg.transform.localPosition = new Vector3(0f, 0.30f, 0.52f);
                signBg.transform.localScale = new Vector3(0.46f, 0.16f, 0.045f);
                signBg.GetComponent<Renderer>().sharedMaterial = signBoardMat;
                Object.DestroyImmediate(signBg.GetComponent<Collider>());

                // 3D Level Sign text in front of plaque
                GameObject signObj = new GameObject("LevelSign");
                signObj.transform.SetParent(house.transform, false);
                signObj.transform.localPosition = new Vector3(0f, 0.30f, 0.548f);
                signObj.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
                signObj.transform.localScale = new Vector3(0.24f, 0.31f, 0.24f);
                var signTmp = signObj.AddComponent<TextMeshPro>();
                signTmp.rectTransform.sizeDelta = new Vector2(1.8f, 0.45f);
                signTmp.text = $"Урок {levelNum}";
                signTmp.fontSize = 3.0f;
                signTmp.fontStyle = FontStyles.Bold;
                signTmp.alignment = TextAlignmentOptions.Center;
                signTmp.color = Color.white;

                // Entrance Trigger (in front of the door on +Z)
                GameObject triggerObj = new GameObject("EntranceTrigger");
                triggerObj.transform.SetParent(house.transform, false);
                triggerObj.transform.localPosition = new Vector3(0f, -0.25f, 0.76f);
                triggerObj.transform.localScale = new Vector3(0.75f, 0.75f, 0.75f);

                var boxCol = triggerObj.AddComponent<BoxCollider>();
                boxCol.isTrigger = true;
                boxCol.size = new Vector3(1.1f, 1.1f, 0.9f);

                var trigger = triggerObj.AddComponent<HouseTrigger>();

                // Active Beacon (Animated floating diamond marker above roof)
                GameObject beacon = new GameObject("ActiveBeacon");
                beacon.transform.SetParent(house.transform, false);
                beacon.transform.localPosition = new Vector3(0f, 1.32f, 0f);
                beacon.transform.localScale = new Vector3(0.14f, 0.22f, 0.14f);
                beacon.AddComponent<MeshFilter>().sharedMesh = diamondMesh;
                beacon.AddComponent<MeshRenderer>().sharedMaterial = beaconMat;
                beacon.AddComponent<BeaconAnimator>();
                beacon.SetActive(levelNum == 1);

                // Lock Visual (Red lock indicator on the front door)
                GameObject lockVis = GameObject.CreatePrimitive(PrimitiveType.Cube);
                lockVis.name = "LockVisual";
                lockVis.transform.SetParent(house.transform, false);
                lockVis.transform.localPosition = new Vector3(0f, -0.18f, 0.545f);
                lockVis.transform.localScale = new Vector3(0.15f, 0.17f, 0.06f);
                lockVis.GetComponent<Renderer>().sharedMaterial = lockMat;
                Object.DestroyImmediate(lockVis.GetComponent<Collider>());
                lockVis.SetActive(levelNum > 1);

                // Serialized link in HouseTrigger
                SerializedObject so = new SerializedObject(trigger);
                so.FindProperty("lessonNumber").intValue = levelNum;
                so.FindProperty("lessonTitle").stringValue = $"Урок {levelNum}";
                so.FindProperty("activeBeacon").objectReferenceValue = beacon;
                so.FindProperty("lockVisual").objectReferenceValue = lockVis;

                string assetPath = $"Assets/Data/Lessons/LessonData_Level{levelNum}.asset";
                var lessonAsset = AssetDatabase.LoadAssetAtPath<LessonData>(assetPath);
                if (lessonAsset != null)
                {
                    so.FindProperty("lessonData").objectReferenceValue = lessonAsset;
                }
                so.ApplyModifiedProperties();

                // Pathway from Central Plaza to House Porch
                Vector3 pathStart = Vector3.zero;
                Vector3 porchWorld = new Vector3(x, 0f, z) + house.transform.forward * 4.65f;
                houseCenters.Add(new Vector3(x, 0f, z));
                porchCenters.Add(porchWorld);

                Vector3 pathMid = (pathStart + porchWorld) * 0.5f;
                float pathLen = Vector3.Distance(pathStart, porchWorld);

                GameObject path = GameObject.CreatePrimitive(PrimitiveType.Cube);
                path.name = $"Path_Level_{levelNum}";
                path.transform.SetParent(envParent.transform, false);
                path.transform.position = new Vector3(pathMid.x, 0.010f, pathMid.z);
                path.transform.rotation = Quaternion.LookRotation(porchWorld - pathStart);
                path.transform.localScale = new Vector3(2.2f, 0.015f, pathLen);
                path.GetComponent<Renderer>().sharedMaterial = pathMat;
                Object.DestroyImmediate(path.GetComponent<Collider>());

                // Stylized street lantern near alternate paths
                if (i % 2 == 0)
                {
                    Vector3 sideOffset = Vector3.Cross(Vector3.up, (porchWorld - pathStart).normalized) * 2.8f;
                    Vector3 lampPos = Vector3.Lerp(pathStart, porchWorld, 0.65f) + sideOffset;
                    SpawnLampPost(envParent.transform, $"LampPost_{levelNum}", lampPos, coneMesh, lampPostMat, plinthMat, windowMat);
                }

                // Alternating trees between houses
                if (i < 9)
                {
                    float treeAngle = ((i + 0.5f) - 4.5f) * 16f * Mathf.Deg2Rad;
                    float treeRadius = 47f;
                    float tx = Mathf.Sin(treeAngle) * treeRadius;
                    float tz = Mathf.Cos(treeAngle) * treeRadius - 14f;

                    if (i % 2 == 0)
                        SpawnPineTree(envParent.transform, new Vector3(tx, 0f, tz), 1.3f, coneMesh, trunkMat, pineMat);
                    else
                        SpawnLeafyTree(envParent.transform, new Vector3(tx, 0f, tz), 1.25f, trunkMat, leavesMat);
                }
            }

            // Outer forest & nature ring (trees, bushes, rocks)
            for (int t = 0; t < 24; t++)
            {
                float a = (t / 24f) * Mathf.PI * 2f;
                float r = (t % 2 == 0) ? 58f : 65f;
                Vector3 pos = new Vector3(Mathf.Sin(a) * r, 0f, Mathf.Cos(a) * r - 10f);

                if (t % 3 == 0)
                    SpawnLeafyTree(envParent.transform, pos, 1.4f + (t % 3) * 0.25f, trunkMat, leavesMat);
                else
                    SpawnPineTree(envParent.transform, pos, 1.45f + (t % 2) * 0.35f, coneMesh, trunkMat, pineMat);

                if (t % 2 == 1)
                {
                    GameObject rock = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    rock.name = $"Boulder_{t}";
                    rock.transform.SetParent(envParent.transform, false);
                    rock.transform.position = pos + new Vector3(2.8f, 0.45f, 1.6f);
                    rock.transform.localScale = new Vector3(2.2f, 1.3f, 1.9f);
                    rock.GetComponent<Renderer>().sharedMaterial = rockMat;
                }
            }

            // Bushes around the inner meadow
            for (int b = 0; b < 14; b++)
            {
                float ba = (b / 14f) * Mathf.PI * 2f + 0.2f;
                float br = 22f + (b % 3) * 6f;
                Vector3 bPos = new Vector3(Mathf.Sin(ba) * br, 0.45f, Mathf.Cos(ba) * br - 8f);
                if (Vector3.Distance(bPos, Vector3.zero) < 11f) continue;

                bool onPath = false;
                for (int pIdx = 0; pIdx < porchCenters.Count; pIdx++)
                {
                    if (DistanceToSegmentXZ(bPos, Vector3.zero, porchCenters[pIdx]) < 2.6f)
                    {
                        onPath = true;
                        break;
                    }
                }
                if (onPath) continue;

                GameObject bush = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                bush.name = $"Bush_{b}";
                bush.transform.SetParent(envParent.transform, false);
                bush.transform.position = bPos;
                bush.transform.localScale = new Vector3(1.6f, 1.1f, 1.6f);
                bush.GetComponent<Renderer>().sharedMaterial = leavesMat;
                Object.DestroyImmediate(bush.GetComponent<Collider>());
            }

            // 3D Meadow Grass Tufts & Wildflowers across the field
            GameObject meadowParent = new GameObject("Meadow_Grass");
            meadowParent.transform.SetParent(envParent.transform, false);
            var meadowRng = new System.Random(2026);

            for (int g = 0; g < 420; g++)
            {
                float gx = (float)(meadowRng.NextDouble() * 110.0 - 55.0);
                float gz = (float)(meadowRng.NextDouble() * 110.0 - 50.0);
                Vector3 gPos = new Vector3(gx, 0f, gz);

                // Keep off Central Plaza
                if (Vector3.Distance(gPos, Vector3.zero) < 7.8f) continue;

                // Keep off Houses
                bool nearHouse = false;
                for (int hIdx = 0; hIdx < houseCenters.Count; hIdx++)
                {
                    if (Vector3.Distance(gPos, houseCenters[hIdx]) < 5.6f)
                    {
                        nearHouse = true;
                        break;
                    }
                }
                if (nearHouse) continue;

                // Keep off Stone Paths
                bool nearPath = false;
                for (int pIdx = 0; pIdx < porchCenters.Count; pIdx++)
                {
                    if (DistanceToSegmentXZ(gPos, Vector3.zero, porchCenters[pIdx]) < 1.85f)
                    {
                        nearPath = true;
                        break;
                    }
                }
                if (nearPath) continue;

                GameObject tuft = new GameObject($"Grass_{g}");
                tuft.transform.SetParent(meadowParent.transform, false);
                tuft.transform.position = gPos;
                tuft.transform.rotation = Quaternion.Euler(0f, (float)meadowRng.NextDouble() * 360f, 0f);
                float gs = 1.05f + (float)meadowRng.NextDouble() * 0.70f;
                tuft.transform.localScale = new Vector3(gs, gs, gs);
                tuft.AddComponent<MeshFilter>().sharedMesh = grassTuftMesh;
                var tuftRend = tuft.AddComponent<MeshRenderer>();
                tuftRend.sharedMaterial = grassTuftMat;
                tuftRend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

                // Add occasional wildflowers alongside grass tufts
                if (g % 3 == 0)
                {
                    GameObject flower = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    flower.name = $"Flower_{g}";
                    flower.transform.SetParent(tuft.transform, false);
                    flower.transform.localPosition = new Vector3(0.08f, 0.36f, 0.04f);
                    flower.transform.localScale = new Vector3(0.14f, 0.09f, 0.14f);
                    int fType = g % 9;
                    flower.GetComponent<Renderer>().sharedMaterial = (fType == 0) ? flowerMat : (fType == 3 ? yellowFlowerMat : whiteFlowerMat);
                    Object.DestroyImmediate(flower.GetComponent<Collider>());
                }
            }

            // Scenic Rolling Green Hills around horizon
            for (int h = 0; h < 18; h++)
            {
                float ha = (h / 18f) * Mathf.PI * 2f;
                float hr = 92f + (h % 3) * 8f;
                Vector3 hPos = new Vector3(Mathf.Sin(ha) * hr, -2f, Mathf.Cos(ha) * hr - 10f);

                GameObject hill = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                hill.name = $"HorizonHill_{h}";
                hill.transform.SetParent(envParent.transform, false);
                hill.transform.position = hPos;
                float w = 36f + (h % 3) * 10f;
                float height = 14f + (h % 4) * 5f;
                hill.transform.localScale = new Vector3(w, height, w);
                hill.GetComponent<Renderer>().sharedMaterial = hillMat;
                Object.DestroyImmediate(hill.GetComponent<Collider>());
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[Jois] Деревня обновлена: красивые фонари со светом, 3D-трава с цветами на лугу, крупные домики и холмы!");
        }

        [MenuItem("Tools/Jois/3. Сгенерировать все 10 ассетов уроков C++ (ScriptableObjects)", false, 3)]
        [MenuItem("Window/Jois/3. Сгенерировать все 10 ассетов уроков C++ (ScriptableObjects)", false, 3)]
        public static void GenerateAllLessonAssets()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Data"))
            {
                AssetDatabase.CreateFolder("Assets", "Data");
            }
            if (!AssetDatabase.IsValidFolder("Assets/Data/Lessons"))
            {
                AssetDatabase.CreateFolder("Assets/Data", "Lessons");
            }

            // Level 1: Quiz
            CreateOrUpdateLesson(1, "Урок 1: Врата C++",
                "Любая исполняемая программа на C++ обязана содержать точку входа — функцию main().\n\n" +
                "Директива #include <iostream> подключает заголовочный файл для работы со стандартными потоками вывода (std::cout) и ввода (std::cin).\n\n" +
                "Инструкция return 0; сигнализирует операционной системе, что программа завершилась успешно.",
                LessonType.Quiz,
                "С какой функции операционная система всегда начинает выполнение программы на C++?",
                new string[] { "start()", "int main()", "program()" },
                1,
                "Стандарт языка C++ строго определяет функцию int main() как обязательную точку входа в программу.",
                "", new string[0], 0, "", "");

            // Level 2: FindBug
            CreateOrUpdateLesson(2, "Урок 2: Лавка типов",
                "Язык C++ — язык со статической строгой типизацией. Переменная каждого типа может хранить только совместимые с ней значения:\n\n" +
                "• int — целые числа (42, -5)\n" +
                "• double / float — числа с плавающей точкой (3.14)\n" +
                "• char — одиночный символ в одинарных кавычках ('A')\n" +
                "• bool — логическое значение (true / false)\n\n" +
                "Двойные кавычки (\"...\") задают строковый литерал, а не одиночный символ char!",
                LessonType.FindBug,
                "", new string[0], 0, "",
                "Найдите строку с некорректным присваиванием типа данных:",
                new string[] {
                    "1: #include <iostream>",
                    "2: int main() {",
                    "3:     int age = 19;",
                    "4:     double gpa = 4.75;",
                    "5:     char group = \"A\";",
                    "6:     bool isStudent = true;",
                    "7:     return 0;",
                    "8: }"
                },
                4, // 0-based index corresponding to line 5
                "Для типа char используются одинарные кавычки ('A'). Двойные кавычки задают строку!",
                "Обратите внимание на типы кавычек для переменной символьного типа char.");

            // Level 3: Quiz
            CreateOrUpdateLesson(3, "Урок 3: Почта ввода-вывода",
                "Для вывода данных на экран используется поток std::cout в паре с оператором вставки << (стрелки направлены к экрану).\n\n" +
                "Для считывания данных с клавиатуры используется поток std::cin с оператором извлечения >> (стрелки направлены в переменную).\n\n" +
                "Пример: std::cout << x; // Вывод x\nstd::cin >> x; // Ввод x",
                LessonType.Quiz,
                "Какой оператор используется для передачи значения переменной в поток вывода std::cout?",
                new string[] { ">>", "<<", "->" },
                1,
                "Оператор << (stream insertion) направляет поток данных в std::cout.",
                "", new string[0], 0, "", "");

            // Level 4: FindBug
            CreateOrUpdateLesson(4, "Урок 4: Развилка решений",
                "В языке C++ оператор = — это оператор присваивания, а оператор == — оператор проверки на равенство.\n\n" +
                "Написание if (x = 5) не сравнивает x с 5, а записывает 5 в x, возвращая true.\n" +
                "Всегда используйте == для проверки равенства двух значений!",
                LessonType.FindBug,
                "", new string[0], 0, "",
                "Найдите логическую ошибку в проверке условия:",
                new string[] {
                    "1: #include <iostream>",
                    "2: int main() {",
                    "3:     int score = 100;",
                    "4:     if (score = 100) {",
                    "5:         std::cout << \"Победа!\";",
                    "6:     }",
                    "7:     return 0;",
                    "8: }"
                },
                3, // line 4
                "В условии if случайно использовано присваивание (=) вместо проверки на равенство (==).",
                "Проверьте, действительно ли происходит сравнение или же это присваивание.");

            // Level 5: Quiz
            CreateOrUpdateLesson(5, "Урок 5: Мельница циклов",
                "Цикл for состоит из трёх секций:\nfor (инициализация; условие; шаг) { тело_цикла; }\n\n" +
                "Если счетчик начинает с 0 и цикл идет пока i < 5, то i последовательно примет значения: 0, 1, 2, 3, 4.\n" +
                "При i = 5 условие 5 < 5 станет ложным, и цикл остановится.",
                LessonType.Quiz,
                "Сколько раз выполнится тело цикла for (int i = 0; i < 5; i++)?",
                new string[] { "4 раза", "5 раз", "6 раз" },
                1,
                "Цикл выполнится ровно 5 раз: для значений i = 0, 1, 2, 3, 4.",
                "", new string[0], 0, "", "");

            // Level 6: FindBug
            CreateOrUpdateLesson(6, "Урок 6: Склад массивов",
                "Массивы в C++ индексируются строго с нуля (0).\n\n" +
                "Массив размера N (например, int numbers[5]) содержит элементы с индексами от 0 до N - 1 (то есть 0, 1, 2, 3, 4).\n\n" +
                "Обращение к numbers[5] является выходом за границы массива!",
                LessonType.FindBug,
                "", new string[0], 0, "",
                "Найдите строку с выходом за пределы массива:",
                new string[] {
                    "1: #include <iostream>",
                    "2: int main() {",
                    "3:     int numbers[5] = {10, 20, 30, 40, 50};",
                    "4:     std::cout << numbers[0] << std::endl;",
                    "5:     std::cout << numbers[5] << std::endl;",
                    "6:     return 0;",
                    "7: }"
                },
                4, // line 5
                "В массиве из 5 элементов допустимы только индексы 0..4. Обращение к numbers[5] ошибочно!",
                "Помните: если массив размера 5, максимальный допустимый индекс равен 4.");

            // Level 7: Quiz
            CreateOrUpdateLesson(7, "Урок 7: Библиотека строк",
                "В C++ класс std::string из заголовочного файла <string> представляет удобную работу с текстом.\n\n" +
                "Для получения длины строки (количества символов) используются методы .length() или .size().\n\n" +
                "Строки можно складывать через оператор +, выполняя конкатенацию.",
                LessonType.Quiz,
                "Какой метод класса std::string возвращает количество символов в строке?",
                new string[] { ".count()", ".length()", ".sizeof()" },
                1,
                "Методы .length() и .size() в std::string являются синонимами и возвращают текущую длину строки.",
                "", new string[0], 0, "", "");

            // Level 8: FindBug
            CreateOrUpdateLesson(8, "Урок 8: Мастерская функций",
                "Если функция объявлена с возвращаемым типом, отличным от void (например, int, double, bool), она обязана вернуть значение соответствующего типа через оператор return.\n\n" +
                "Отсутствие return в не-void функции приводит к непредсказуемым ошибкам!",
                LessonType.FindBug,
                "", new string[0], 0, "",
                "Найдите ошибку в теле функции:",
                new string[] {
                    "1: #include <iostream>",
                    "2: int multiply(int a, int b) {",
                    "3:     int result = a * b;",
                    "4: }",
                    "5: int main() {",
                    "6:     int val = multiply(4, 5);",
                    "7:     return 0;",
                    "8: }"
                },
                2, // line 3/4 missing return
                "Функция multiply имеет тип возврата int, но в ее теле отсутствует оператор return result;!",
                "Проверьте, возвращает ли функция multiply посчитанное значение.");

            // Level 9: Quiz
            CreateOrUpdateLesson(9, "Урок 9: Башня Памяти",
                "Указатель (например, int* ptr) — это переменная, хранящая адрес ячейки памяти другого объекта.\n\n" +
                "• Оператор & (взятие адреса): ptr = &x;\n" +
                "• Оператор * (разыменование): *ptr возвращает значение переменной x, хранящейся по этому адресу.",
                LessonType.Quiz,
                "Что возвращает операция разыменования *ptr, если ptr хранит адрес переменной x = 42?",
                new string[] { "Адрес памяти переменной x", "Значение 42", "null" },
                1,
                "Операция разыменования *ptr переходит по адресу памяти и возвращает само значение переменной (42).",
                "", new string[0], 0, "", "");

            // Level 10: FindBug
            CreateOrUpdateLesson(10, "Урок 10: Финальный Экзамен",
                "Память, выделенная оператором new[] (для динамических массивов), обязана освобождаться соответствующим оператором delete[].\n\n" +
                "Использование одиночного delete вместо delete[] для массива приводит к утечкам памяти и повреждению кучи (Heap Corruption)!",
                LessonType.FindBug,
                "", new string[0], 0, "",
                "Найдите ошибку освобождения динамической памяти:",
                new string[] {
                    "1: #include <iostream>",
                    "2: void processData() {",
                    "3:     int* array = new int[100];",
                    "4:     array[0] = 42;",
                    "5:     delete array;",
                    "6: }",
                    "7: int main() {",
                    "8:     processData();",
                    "9:     return 0;",
                    "10: }"
                },
                4, // line 5
                "Массив был создан через new int[100], поэтому удаляться обязан через delete[] array;!",
                "Посмотрите, как выделялся массив (new[]) и как он удаляется.");

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log("🎉 [Jois] Все 10 ассетов уроков C++ успешно созданы в Assets/Data/Lessons/!");
        }

        private static void CreateOrUpdateLesson(int num, string title, string theory, LessonType type,
            string qQuestion, string[] qAnswers, int correctQ, string qExpl,
            string bugTask, string[] codeLines, int bugLine, string bugExpl, string hint)
        {
            string path = $"Assets/Data/Lessons/LessonData_Level{num}.asset";
            var lesson = AssetDatabase.LoadAssetAtPath<LessonData>(path);

            if (lesson == null)
            {
                lesson = ScriptableObject.CreateInstance<LessonData>();
                AssetDatabase.CreateAsset(lesson, path);
            }

            SerializedObject so = new SerializedObject(lesson);
            so.FindProperty("lessonNumber").intValue = num;
            so.FindProperty("lessonTitle").stringValue = title;
            so.FindProperty("theoryText").stringValue = theory;
            so.FindProperty("lessonType").enumValueIndex = (int)type;

            so.FindProperty("quizQuestion").stringValue = qQuestion;
            var answersProp = so.FindProperty("quizAnswers");
            answersProp.arraySize = qAnswers.Length;
            for (int i = 0; i < qAnswers.Length; i++)
            {
                answersProp.GetArrayElementAtIndex(i).stringValue = qAnswers[i];
            }
            so.FindProperty("correctQuizIndex").intValue = correctQ;
            so.FindProperty("quizExplanation").stringValue = qExpl;

            so.FindProperty("bugTaskDescription").stringValue = bugTask;
            var linesProp = so.FindProperty("codeLines");
            linesProp.arraySize = codeLines.Length;
            for (int i = 0; i < codeLines.Length; i++)
            {
                linesProp.GetArrayElementAtIndex(i).stringValue = codeLines[i];
            }
            so.FindProperty("bugLineIndex").intValue = bugLine;
            so.FindProperty("bugExplanation").stringValue = bugExpl;
            so.FindProperty("generalHint").stringValue = hint;

            so.ApplyModifiedProperties();
            EditorUtility.SetDirty(lesson);
        }
    }
}
#endif
