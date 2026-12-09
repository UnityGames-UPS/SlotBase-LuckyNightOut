using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Serialization;
using DG.Tweening;
using Spine.Unity;

public class SlotView : MonoBehaviour
{
    private const int ScatterCountForAnticipation = 2;

    [Header("References")]
    [SerializeField] private GameManager gameManager;

    [Header("Win Line Presentation")]
    [Tooltip("Line1 through Line30, in server lineIndex order (0 through 29).")]
    [SerializeField] private List<GameObject> winLineObjects = new List<GameObject>(30);
    [SerializeField] private TMPro.TMP_Text winAmountTopText;
    [SerializeField] private TMPro.TMP_Text winAmountMidText;
    [SerializeField] private TMPro.TMP_Text winAmountBottomText;

    [Header("Symbol Sprites (sl-lno IDs 1-11)")]
    [SerializeField] private Sprite spriteRedWild;          // ID: 1
    [SerializeField] private Sprite spriteTripleSeven;      // ID: 2
    [SerializeField] private Sprite spriteDoubleSeven;      // ID: 3
    [SerializeField] private Sprite spriteSingleSeven;      // ID: 4
    [SerializeField] private Sprite spriteB5R;              // ID: 5
    [SerializeField] private Sprite spriteBar;              // ID: 6
    [SerializeField] private Sprite spriteBells;            // ID: 7
    [SerializeField] private Sprite spriteCherries;         // ID: 8
    [SerializeField] private Sprite spriteFreeGames;        // ID: 9
    [SerializeField] private Sprite spriteWheelBonus;       // ID: 10
    [SerializeField] private Sprite spriteRichHits;         // ID: 11

    // Internal array built from named sprites
    private Sprite[] symbolSprites;

    [Header("Win Animation Sprite Arrays (Fallback when Spine not assigned)")]
    [Tooltip("Animation sprites for Red_Wild (ID 1)"), SerializeField]
    private List<Sprite> animSpritesRedWild;
    [Tooltip("Animation sprites for Triple_Seven (ID 2)"), SerializeField]
    private List<Sprite> animSpritesTripleSeven;
    [Tooltip("Animation sprites for Double_Seven (ID 3)"), SerializeField]
    private List<Sprite> animSpritesDoubleSeven;
    [Tooltip("Animation sprites for Single_Seven (ID 4)"), SerializeField]
    private List<Sprite> animSpritesSingleSeven;
    [Tooltip("Animation sprites for B5R (ID 5)"), SerializeField]
    private List<Sprite> animSpritesB5R;
    [Tooltip("Animation sprites for Bar (ID 6)"), SerializeField]
    private List<Sprite> animSpritesBar;
    [Tooltip("Animation sprites for Bells (ID 7)"), SerializeField]
    private List<Sprite> animSpritesBells;
    [Tooltip("Animation sprites for Cherries (ID 8)"), SerializeField]
    private List<Sprite> animSpritesCherries;
    [Tooltip("Animation sprites for Free_Games (ID 9)"), SerializeField]
    private List<Sprite> animSpritesFreeGames;
    [Tooltip("Animation sprites for Wheel_Bonus (ID 10)"), SerializeField]
    private List<Sprite> animSpritesWheelBonus;
    [Tooltip("Animation sprites for Rich_Hits (ID 11)"), SerializeField]
    private List<Sprite> animSpritesRichHits;

    // Internal array of animation sprite lists
    private List<Sprite>[] animationSpriteArrays;

    [Header("Symbol Spine Assets (IDs 0-11)")]
    [Tooltip("Assign SkeletonDataAsset per sl-lno symbol ID (0=Blank, 1=Red_Wild, 2=Triple_Seven, 3=Double_Seven, 4=Single_Seven, 5=B5R, 6=Bar, 7=Bells, 8=Cherries, 9=Free_Games, 10=Wheel_Bonus, 11=Rich_Hits).")]
    [SerializeField] private SkeletonDataAsset[] symbolSpineAssets = new SkeletonDataAsset[12];
    [Tooltip("Animation name per symbol ID (e.g. 777/77/7 for 77_SkeletonData, Bar_5/Bar for Bar_5_SkeletonData).")]
    [SerializeField] private string[] symbolSpineAnimNames = new string[12]
    {
        "",
        "Symbol_Animation",
        "777",
        "77",
        "7",
        "Bar_5",
        "Bar",
        "animation",
        "animation",
        "Symbol_Animation",
        "Symbol_Animation",
        "Star_Fx"
    };

    [Header("Reel Spine Controllers - 3 controllers per reel")]
    [SerializeField] private List<ReelSpineControllers> reelSpineControllersList = new List<ReelSpineControllers>(5);

    [Header("Reel Containers")]
    [SerializeField] private Transform[] reelTransforms;

    [Header("Spin Strip Images (fixed symbols; never changed while spinning)")]
    [SerializeField] private List<ReelImages> reelImagesList;

    [Header("Win Animation Layer - SlotAnimHolder")]
    [Tooltip("Optional. When empty, SlotView finds SlotAnimHolder and binds its 5 columns x 3 rows automatically.")]
    [SerializeField] private Transform slotAnimHolder;
    [Tooltip("Animation-only Images for each column. They stay hidden until the matching normal result symbol wins.")]
    [FormerlySerializedAs("resultImagesList"), SerializeField] private List<ReelImages> slotAnimationImages = new List<ReelImages>(5);

    [Header("Reel Configuration")]
    [Tooltip("Starting index of the 3 visible symbols in the reel strip (7 for slots 7, 8, 9 in a 10-image strip).")]
    [SerializeField] private int visibleStartIndex = 7;

    [Header("Spin Settings")]
    [SerializeField] private float symbolHeight = 100f;
    [SerializeField] private float spinSpeed = 2000f;
    [SerializeField] private float spinTravelDistance = 800f;
    [Tooltip("Time for one full top-to-bottom reel pass in Normal mode.")]
    [SerializeField] private float normalSpinCycleDuration = 0.55f;
    [Tooltip("Turbo reel speed relative to Normal mode.")]
    [SerializeField] private float turboSpinSpeedMultiplier = 1.4f;
    [Tooltip("Reel pass duration used only by Quick/Skip Spin mode.")]
    [FormerlySerializedAs("spinCycleDuration")]
    [FormerlySerializedAs("fastSpinCycleDuration")]
    [SerializeField] private float quickSpinCycleDuration = 0.27f;
    [SerializeField] private float reelStartStagger = 0.08f;
    [SerializeField] private float reelStopStagger = 0.12f;
    private const float NormalReelStopStagger = 0.4f;
    private const float TurboReelStopStagger = 0.2f;

    [Header("Win Animation Settings")]
    [SerializeField] private float winPopDuration = 0.4f;
    [SerializeField] private int winPopRepeat = 3;


    [Header("Stop Animation Settings")]
    [Tooltip("Duration of the reel settle tween back to the resting anchored Y position.")]
    [SerializeField] private float reelLandingDuration = 0.25f;
    [SerializeField] private float stopOvershootDistance = 35f;
    [SerializeField] private float stopOvershootDuration = 0.12f;
    [SerializeField] private float quickStopOvershoot = 15f;

    [Header("Scatter Anticipation")]
    [Tooltip("Anticipation visuals for reels 2 through 5, in that order.")]
    [SerializeField] private GameObject[] scatterAnticipationObjects = new GameObject[4];
    [SerializeField, Min(0f)] private float scatterAnticipationDuration = 3f;
    [SerializeField, Min(0f)] private float scatterAnticipationSoundFadeDuration = 0.4f;
    [SerializeField, Min(1f)] private float scatterAnticipationSpeedMultiplier = 1.5f;

    [Header("Quick Spin Settings")]
    [SerializeField] private float quickStopDuration = 0.2f;
    [SerializeField] private int minSpinCyclesBeforeStop = 3;


    [Header("Win Animation Settings")]
    [SerializeField] private float winAnimationDuration = 3.0f; // Total duration each win symbol animation plays
    [SerializeField] private float winSymbolLoopDuration = 1.5f;
    [SerializeField] private int winSymbolLoopCount = 3;
    [Tooltip("Delay between enabling winBox overlay and starting the ImageAnimation - for sync timing")]
    [SerializeField] private float winLineBoxToAnimationDelay = 0.05f;

    [Header("Symbol Info Card")]
    [SerializeField] private SymbolInfoCard symbolInfoCard;


    private float middlePosition = 0f;
    private RectTransform[] reelRectTransforms;
    private float[] reelRestingAnchoredY;


    private List<Tween> spinTweens = new List<Tween>();
    private List<Tween> winTweens = new List<Tween>();
    private List<int> reelCycleCount = new List<int>();
    private readonly float[] reelCycleBaseDurations = new float[5];
    private readonly bool[] reelIsAnticipating = new bool[5];
    private Coroutine winAnimationCoroutine;
    private Coroutine loopingWinSymbolsCoroutine;


    internal List<List<int>> currentDisplayMatrix;

    private bool isSpinning;

    #region Initialization

    private void Awake()
    {
        middlePosition = transform.localPosition.y;
        BuildSymbolSpriteArray();
        BindSpinStripImages();
        BindResultAndAnimationLayer();
        InitializeReels();
    }

    private void Start()
    {
        if (symbolSprites == null || symbolSprites.Length == 0)
        {
            BuildSymbolSpriteArray();
        }
        DisableAllOverlays();
        HideWinLinePresentation();
        StopAllScatterAnticipationVisuals();
        SetupSymbolButtons();
    }

    private void DisableAllOverlays()
    {
        StopAnimationOverlays();
        if (symbolInfoCard) symbolInfoCard.HideCard();
    }

    private void SetupSymbolButtons()
    {
        if (reelImagesList == null) return;
        for (int col = 0; col < reelImagesList.Count; col++)
        {
            for (int row = 0; row < 3; row++)
            {
                Image img = GetNormalResultImage(col, row);
                if (img != null)
                {
                    SymbolButtonHandler btnHandler = img.GetComponent<SymbolButtonHandler>();
                    if (btnHandler == null)
                    {
                        btnHandler = img.gameObject.AddComponent<SymbolButtonHandler>();
                    }
                    btnHandler.Init(col, row, this);
                }
            }
        }
    }

    private void BindSpinStripImages()
    {
        if (HasCompleteSpinStrips()) return;

        reelImagesList = new List<ReelImages>(5);
        int columnCount = reelTransforms == null ? 0 : Mathf.Min(5, reelTransforms.Length);

        for (int col = 0; col < columnCount; col++)
        {
            ReelImages strip = new ReelImages();
            strip.images.Clear();
            Transform reelTransform = reelTransforms[col];

            if (reelTransform != null)
            {
                for (int childIndex = 0; childIndex < reelTransform.childCount; childIndex++)
                {
                    Image image = reelTransform.GetChild(childIndex).GetComponent<Image>();
                    if (image != null) strip.images.Add(image);
                }
            }

            reelImagesList.Add(strip);
        }

        if (!HasCompleteSpinStrips())
            Debug.LogError("[SlotView] Each regular reel must contain at least 3 Image children.");
    }

    private bool HasCompleteSpinStrips()
    {
        if (reelImagesList == null || reelImagesList.Count < 5) return false;

        for (int col = 0; col < 5; col++)
        {
            ReelImages strip = reelImagesList[col];
            if (strip == null || strip.images == null || strip.images.Count < 3) return false;
            for (int index = 0; index < strip.images.Count; index++)
                if (strip.images[index] == null) return false;
        }

        return true;
    }

    private void BindResultAndAnimationLayer()
    {
        if (!HasCompleteResultLayer())
        {
            if (slotAnimHolder == null)
            {
                GameObject holderObject = GameObject.Find("SlotAnimHolder");
                if (holderObject != null) slotAnimHolder = holderObject.transform;
            }

            if (slotAnimHolder != null)
            {
                slotAnimationImages = new List<ReelImages>(5);
                int columnCount = Mathf.Min(5, slotAnimHolder.childCount);

                for (int col = 0; col < columnCount; col++)
                {
                    Transform column = slotAnimHolder.GetChild(col);
                    ReelImages resultColumn = new ReelImages();
                    resultColumn.images.Clear();

                    int rowCount = Mathf.Min(3, column.childCount);
                    for (int row = 0; row < rowCount; row++)
                    {
                        resultColumn.images.Add(column.GetChild(row).GetComponent<Image>());
                    }

                    slotAnimationImages.Add(resultColumn);
                }
            }
        }

        if (!HasCompleteResultLayer())
        {
            Debug.LogError("[SlotView] SlotAnimHolder must contain 5 columns with 3 Image children in each column.");
        }
    }

    private bool HasCompleteResultLayer()
    {
        if (slotAnimationImages == null || slotAnimationImages.Count < 5) return false;

        for (int col = 0; col < 5; col++)
        {
            if (slotAnimationImages[col] == null || slotAnimationImages[col].images == null || slotAnimationImages[col].images.Count < 3)
                return false;

            for (int row = 0; row < 3; row++)
                if (slotAnimationImages[col].images[row] == null) return false;
        }

        return true;
    }

    internal void HideSymbolInfoCard()
    {
        if (symbolInfoCard != null) symbolInfoCard.HideCard();
    }

    internal void OnBetChanged()
    {
        if (symbolInfoCard != null && symbolInfoCard.gameObject.activeSelf)
        {
            symbolInfoCard.RefreshCard(gameManager);
        }
    }

    internal void OnSymbolClicked(int col, int row, RectTransform symbolRect)
    {
        if (isSpinning)
        {
            if (symbolInfoCard != null) symbolInfoCard.HideCard();
            return;
        }

        if (currentDisplayMatrix == null || col >= currentDisplayMatrix.Count || row >= currentDisplayMatrix[col].Count)
        {
            return;
        }

        int symbolId = currentDisplayMatrix[col][row];
        if (symbolInfoCard != null)
        {
            symbolInfoCard.ShowCard(symbolId, col, row, symbolRect, gameManager);
        }
    }

    private GameObject GetAnimationObject(int column, int row)
    {
        if (slotAnimationImages == null || column < 0 || column >= slotAnimationImages.Count) return null;

        ReelImages animationColumn = slotAnimationImages[column];
        if (animationColumn == null || animationColumn.images == null || row < 0 || row >= animationColumn.images.Count)
            return null;

        Image animationImage = animationColumn.images[row];
        return animationImage != null ? animationImage.gameObject : null;
    }

    private void SynchronizeWinBoxLoop(GameObject symbolAnimationObject, ImageAnimation symbolAnimation)
    {
        if (symbolAnimationObject == null) return;

        // Each SlotAnimHolder symbol has its WinBox as a child. The symbol
        // completes two loops while the WinBox completes one loop over the
        // same total duration, so both reach a clean boundary together.
        float winBoxLoopDuration = winSymbolLoopDuration * 2f;
        ImageAnimation[] childAnimations = symbolAnimationObject.GetComponentsInChildren<ImageAnimation>(true);

        foreach (ImageAnimation childAnimation in childAnimations)
        {
            if (childAnimation == null || childAnimation == symbolAnimation) continue;

            childAnimation.SetLoopDuration(winBoxLoopDuration);
            childAnimation.doLoopAnimation = true;
            childAnimation.onLoopComplete = null;
        }
    }

    private static List<ImageAnimation> GetWinBoxAnimations(GameObject symbolAnimationObject, ImageAnimation symbolAnimation)
    {
        List<ImageAnimation> winBoxAnimations = new List<ImageAnimation>();
        if (symbolAnimationObject == null) return winBoxAnimations;

        ImageAnimation[] childAnimations = symbolAnimationObject.GetComponentsInChildren<ImageAnimation>(true);
        foreach (ImageAnimation childAnimation in childAnimations)
        {
            if (childAnimation == null || childAnimation == symbolAnimation) continue;
            if (childAnimation.gameObject.activeSelf && childAnimation.HasAnimationFrames())
                winBoxAnimations.Add(childAnimation);
        }

        return winBoxAnimations;
    }

    private List<Sprite> GetLoopingSymbolFrames(int symbolId)
    {
        if (animationSpriteArrays == null || symbolId < 0 || symbolId >= animationSpriteArrays.Length)
            return null;

        List<Sprite> frames = animationSpriteArrays[symbolId];
        if (frames == null || frames.Count == 0) return frames;

        // The serialized animation lists begin with the normal stopped symbol.
        // Showing that duplicate base sprite at every wrap makes a continuous
        // loop look as though it briefly switched off. Exclude it at runtime;
        // the source list and Inspector configuration remain unchanged.
        if (frames.Count > 1 && symbolSprites != null && symbolId < symbolSprites.Length && frames[0] == symbolSprites[symbolId])
            return frames.GetRange(1, frames.Count - 1);

        return frames;
    }

    private void BuildSymbolSpriteArray()
    {
        // Build the symbol sprite array from named sl-lno sprite fields (IDs 1-11)
        symbolSprites = new Sprite[12];
        symbolSprites[1] = spriteRedWild;
        symbolSprites[2] = spriteTripleSeven;
        symbolSprites[3] = spriteDoubleSeven;
        symbolSprites[4] = spriteSingleSeven;
        symbolSprites[5] = spriteB5R;
        symbolSprites[6] = spriteBar;
        symbolSprites[7] = spriteBells;
        symbolSprites[8] = spriteCherries;
        symbolSprites[9] = spriteFreeGames;
        symbolSprites[10] = spriteWheelBonus;
        symbolSprites[11] = spriteRichHits;

        // Validate sl-lno symbol IDs 1..11
        for (int i = 1; i < symbolSprites.Length; i++)
        {
            if (symbolSprites[i] == null)
            {
                Debug.LogError($"[SlotView] Symbol sprite at index {i} is not assigned in inspector!");
            }
        }

        // Build the fallback animation sprite arrays (IDs 1-11)
        animationSpriteArrays = new List<Sprite>[12];
        animationSpriteArrays[1] = animSpritesRedWild;
        animationSpriteArrays[2] = animSpritesTripleSeven;
        animationSpriteArrays[3] = animSpritesDoubleSeven;
        animationSpriteArrays[4] = animSpritesSingleSeven;
        animationSpriteArrays[5] = animSpritesB5R;
        animationSpriteArrays[6] = animSpritesBar;
        animationSpriteArrays[7] = animSpritesBells;
        animationSpriteArrays[8] = animSpritesCherries;
        animationSpriteArrays[9] = animSpritesFreeGames;
        animationSpriteArrays[10] = animSpritesWheelBonus;
        animationSpriteArrays[11] = animSpritesRichHits;
    }

    private void InitializeReels()
    {
        int reelCount = reelTransforms != null ? reelTransforms.Length : 0;
        reelRectTransforms = new RectTransform[reelCount];
        reelRestingAnchoredY = new float[reelCount];

        for (int i = 0; i < reelCount; i++)
        {
            if (reelTransforms[i] != null)
            {
                reelRectTransforms[i] = reelTransforms[i] as RectTransform;
                reelRestingAnchoredY[i] = reelRectTransforms[i] != null
                    ? reelRectTransforms[i].anchoredPosition.y
                    : reelTransforms[i].localPosition.y;
            }
        }

        middlePosition = reelCount > 0 ? reelRestingAnchoredY[0] : 0f;

        // Use the real scene spacing so loop boundaries stay aligned with the
        // symbol grid even if the Inspector value is out of date.
        float detectedSymbolPitch = GetSymbolPitch(0);
        if (detectedSymbolPitch > 0f)
            symbolHeight = detectedSymbolPitch;

        int rowCount = (gameManager != null && gameManager.gameConfig != null) ? gameManager.gameConfig.rowCount : 3;

        currentDisplayMatrix = new List<List<int>>();
        for (int col = 0; col < 5; col++)
        {
            var defaultCol = new List<int>();
            for (int r = 0; r < rowCount; r++)
            {
                Image sceneImage = GetNormalResultImage(col, r);
                if (sceneImage != null && sceneImage.sprite == null)
                {
                    Sprite fallbackSprite = GetRandomAssignedSprite();
                    if (fallbackSprite != null) sceneImage.sprite = fallbackSprite;
                }
                defaultCol.Add(GetSymbolId(sceneImage != null ? sceneImage.sprite : null));
            }
            PopulateBufferSymbols(col);
            currentDisplayMatrix.Add(defaultCol);
            reelCycleCount.Add(0);
        }
    }

    private float GetReelRestingY(int columnIndex)
    {
        if (reelRestingAnchoredY != null && columnIndex >= 0 && columnIndex < reelRestingAnchoredY.Length)
            return reelRestingAnchoredY[columnIndex];
        return middlePosition;
    }

    private RectTransform GetReelRectTransform(int columnIndex)
    {
        if (reelRectTransforms != null && columnIndex >= 0 && columnIndex < reelRectTransforms.Length)
            return reelRectTransforms[columnIndex];
        return null;
    }

    #endregion

    #region Symbol Display

    private void SetResultSymbols(int columnIndex, List<int> visibleSymbolIds)
    {
        if (reelImagesList == null || columnIndex < 0 || columnIndex >= reelImagesList.Count)
        {
            Debug.LogError($"SetResultSymbols: Invalid column index {columnIndex}");
            return;
        }

        int rowCount = (gameManager != null && gameManager.gameConfig != null) ? gameManager.gameConfig.rowCount : 3;

        if (visibleSymbolIds == null || visibleSymbolIds.Count != rowCount)
        {
            Debug.LogError($"SetResultSymbols: Invalid visibleSymbolIds count {visibleSymbolIds?.Count}, expected {rowCount}");
            return;
        }

        for (int row = 0; row < rowCount; row++)
        {
            Image resultImage = GetNormalResultImage(columnIndex, row);
            if (resultImage != null)
            {
                int symbolId = visibleSymbolIds[row];
                resultImage.gameObject.SetActive(true);
                resultImage.enabled = true;
                resultImage.sprite = GetSymbolSprite(symbolId);
                resultImage.preserveAspect = true;
                resultImage.transform.localScale = Vector3.one;
                Color color = resultImage.color;
                resultImage.color = new Color(color.r, color.g, color.b, 1f);
            }
        }

        PopulateBufferSymbols(columnIndex);
    }

    private void PopulateBufferSymbols(int columnIndex)
    {
        if (reelImagesList == null || columnIndex < 0 || columnIndex >= reelImagesList.Count) return;
        ReelImages reel = reelImagesList[columnIndex];
        if (reel == null || reel.images == null || reel.images.Count == 0) return;

        int rowCount = (gameManager != null && gameManager.gameConfig != null) ? gameManager.gameConfig.rowCount : 3;
        int startIndex = GetVisibleStartIndex(reel.images.Count, rowCount);
        int visibleEndIndex = startIndex + rowCount;

        for (int i = 0; i < reel.images.Count; i++)
        {
            if (i >= startIndex && i < visibleEndIndex) continue;

            Image bufferImage = reel.images[i];
            if (bufferImage == null) continue;

            Sprite randomSprite = GetRandomAssignedSprite();
            if (randomSprite != null)
            {
                bufferImage.gameObject.SetActive(true);
                bufferImage.enabled = true;
                bufferImage.sprite = randomSprite;
                bufferImage.preserveAspect = true;
            }
        }
    }

    private Sprite GetRandomAssignedSprite()
    {
        if (symbolSprites == null || symbolSprites.Length == 0)
            BuildSymbolSpriteArray();

        if (symbolSprites == null) return null;

        List<Sprite> validSprites = new List<Sprite>(symbolSprites.Length);
        for (int i = 1; i < symbolSprites.Length; i++)
        {
            if (symbolSprites[i] != null)
                validSprites.Add(symbolSprites[i]);
        }

        if (validSprites.Count == 0) return null;
        return validSprites[Random.Range(0, validSprites.Count)];
    }

    private int GetVisibleStartIndex(int stripCount, int rowCount)
    {
        int maxStart = Mathf.Max(0, stripCount - rowCount);
        return Mathf.Clamp(visibleStartIndex, 0, maxStart);
    }

    private Image GetNormalResultImage(int column, int row)
    {
        if (reelImagesList == null || column < 0 || column >= reelImagesList.Count) return null;
        ReelImages reel = reelImagesList[column];
        if (reel == null || reel.images == null || row < 0 || row >= 3) return null;

        int startIndex = GetVisibleStartIndex(reel.images.Count, 3);
        int imageIndex = startIndex + row;

        return imageIndex < reel.images.Count ? reel.images[imageIndex] : null;
    }

    private void SetAnimationColumnVisible(int column, bool visible)
    {
        if (slotAnimationImages == null || column < 0 || column >= slotAnimationImages.Count) return;
        ReelImages resultColumn = slotAnimationImages[column];
        if (resultColumn == null || resultColumn.images == null) return;

        foreach (Image image in resultColumn.images)
        {
            if (image == null) continue;
            image.DOKill();
            Color color = image.color;
            image.color = new Color(color.r, color.g, color.b, 1f);
            image.gameObject.SetActive(visible);
        }

        if (!visible && reelSpineControllersList != null && column < reelSpineControllersList.Count)
        {
            ReelSpineControllers spineColumn = reelSpineControllersList[column];
            if (spineColumn != null && spineColumn.controllers != null)
            {
                foreach (SpineAnimController controller in spineColumn.controllers)
                {
                    if (controller == null) continue;
                    controller.Stop();
                    controller.gameObject.SetActive(false);
                }
            }
        }
    }

    private void SetNormalResultVisible(int column, int row, bool visible)
    {
        Image image = GetNormalResultImage(column, row);
        if (image == null) return;

        image.DOKill();
        Color color = image.color;
        image.color = new Color(color.r, color.g, color.b, 1f);
        image.gameObject.SetActive(visible);
    }

    private void StopAnimationOverlays()
    {
        if (slotAnimationImages == null) return;

        for (int col = 0; col < slotAnimationImages.Count; col++)
        {
            ReelImages resultColumn = slotAnimationImages[col];
            if (resultColumn == null || resultColumn.images == null) continue;

            for (int row = 0; row < resultColumn.images.Count; row++)
            {
                Image image = resultColumn.images[row];
                if (image == null) continue;

                ImageAnimation animation = image.GetComponent<ImageAnimation>();
                if (animation != null)
                {
                    animation.onLoopComplete = null;
                    animation.doLoopAnimation = false;
                }

                image.gameObject.SetActive(false);
                animation?.StopAnimation();
                SetNormalResultVisible(col, row, true);
            }
        }

        if (reelSpineControllersList != null)
        {
            for (int col = 0; col < reelSpineControllersList.Count; col++)
            {
                ReelSpineControllers spineColumn = reelSpineControllersList[col];
                if (spineColumn == null || spineColumn.controllers == null) continue;

                for (int row = 0; row < spineColumn.controllers.Count; row++)
                {
                    SpineAnimController controller = spineColumn.controllers[row];
                    if (controller == null) continue;
                    controller.Stop();
                    controller.gameObject.SetActive(false);
                    SetNormalResultVisible(col, row, true);
                }
            }
        }
    }

    private SkeletonDataAsset GetSymbolSpineAsset(int symbolId)
    {
        if (symbolSpineAssets == null || symbolId < 0 || symbolId >= symbolSpineAssets.Length)
            return null;
        return symbolSpineAssets[symbolId];
    }

    private string GetSymbolSpineAnimName(int symbolId)
    {
        if (symbolSpineAnimNames == null || symbolId < 0 || symbolId >= symbolSpineAnimNames.Length)
            return null;
        return string.IsNullOrEmpty(symbolSpineAnimNames[symbolId]) ? null : symbolSpineAnimNames[symbolId];
    }

    private SpineAnimController GetSpineController(int column, int row)
    {
        if (reelSpineControllersList != null && column >= 0 && column < reelSpineControllersList.Count)
        {
            ReelSpineControllers spineColumn = reelSpineControllersList[column];
            if (spineColumn != null && spineColumn.controllers != null && row >= 0 && row < spineColumn.controllers.Count)
            {
                if (spineColumn.controllers[row] != null)
                    return spineColumn.controllers[row];
            }
        }

        GameObject animGO = GetAnimationObject(column, row);
        return animGO != null ? animGO.GetComponentInChildren<SpineAnimController>(true) : null;
    }

    private Sprite GetSymbolSprite(int symbolId)
    {
        if (symbolSprites == null || symbolSprites.Length == 0)
        {
            BuildSymbolSpriteArray();
        }

        if (symbolSprites == null || symbolSprites.Length == 0)
        {
            Debug.LogError("[SlotView] symbolSprites array is null or empty after BuildSymbolSpriteArray!");
            return null;
        }

        // Validate symbolId range (0-12)
        if (symbolId < 0 || symbolId >= symbolSprites.Length)
        {
            Debug.LogWarning($"[SlotView] Invalid symbolId {symbolId}, using default sprite 0. Total sprites: {symbolSprites.Length}");
            return symbolSprites[0];
        }

        if (symbolSprites[symbolId] == null)
        {
            if (symbolId != 0)
            {
                Debug.LogError($"[SlotView] Symbol sprite for ID {symbolId} is null!");
            }
            return symbolSprites[0];
        }

        return symbolSprites[symbolId];
    }

    private int GetSymbolId(Sprite sprite)
    {
        if (sprite != null && symbolSprites != null)
        {
            for (int symbolId = 0; symbolId < symbolSprites.Length; symbolId++)
            {
                if (symbolSprites[symbolId] == sprite) return symbolId;
            }
        }

        return 0;
    }

    #endregion

    #region Spin Animation

    internal void StartSpin()
    {
        if (isSpinning) return;

        if (symbolInfoCard != null) symbolInfoCard.HideCard();

        isSpinning = true;
        KillAllTweens();
        AudioManager.Instance?.PlaySpinningReel();

        DisableAllOverlays();

        for (int i = 0; i < reelCycleCount.Count; i++)
        {
            reelCycleCount[i] = 0;
        }

        for (int col = 0; col < 5; col++)
        {
            StartReelCycleWithDelay(col, col * reelStartStagger);
        }
    }

    private void StartReelCycleWithDelay(int columnIndex, float delay)
    {
        if (columnIndex >= reelTransforms.Length) return;

        if (delay <= 0f)
        {
            StartReelCycle(columnIndex);
            return;
        }

        Sequence startSequence = DOTween.Sequence();
        startSequence.AppendInterval(delay);

        startSequence.OnComplete(() => {
            if (isSpinning)
            {
                StartReelCycle(columnIndex);
            }
        });

        startSequence.Play();

        if (spinTweens.Count <= columnIndex)
            spinTweens.Add(startSequence);
        else
            spinTweens[columnIndex] = startSequence;
    }

    private void StartReelCycle(int columnIndex)
    {
        if (columnIndex >= reelTransforms.Length) return;
        if (!isSpinning) return;

        RectTransform slotRect = GetReelRectTransform(columnIndex);
        Transform slotTransform = reelTransforms[columnIndex];
        float restingY = GetReelRestingY(columnIndex);

        GetFullStripBounds(columnIndex, out float startOffsetY, out float endOffsetY);
        float totalTravel = Mathf.Max(1f, startOffsetY - endOffsetY);
        float baseCycleDuration = normalSpinCycleDuration > 0f
            ? normalSpinCycleDuration
            : totalTravel / Mathf.Max(1f, spinSpeed);
        reelCycleBaseDurations[columnIndex] = baseCycleDuration;

        // Scroll across the full strip (from bottom buffer symbols to top buffer symbols)
        // so the entire strip traverses the visible window before looping.
        Tween cycleTween;
        if (slotRect != null)
        {
            slotRect.DOKill();
            slotRect.anchoredPosition = new Vector2(slotRect.anchoredPosition.x, restingY + startOffsetY);
            cycleTween = slotRect
                .DOAnchorPosY(restingY + endOffsetY, baseCycleDuration)
                .SetEase(Ease.Linear)
                .SetLoops(-1, LoopType.Restart)
                .OnStepComplete(() =>
                {
                    if (isSpinning && columnIndex < reelCycleCount.Count)
                        reelCycleCount[columnIndex]++;
                });
        }
        else
        {
            slotTransform.DOKill();
            slotTransform.localPosition = new Vector3(slotTransform.localPosition.x, restingY + startOffsetY, 0f);
            cycleTween = slotTransform
                .DOLocalMoveY(restingY + endOffsetY, baseCycleDuration)
                .SetEase(Ease.Linear)
                .SetLoops(-1, LoopType.Restart)
                .OnStepComplete(() =>
                {
                    if (isSpinning && columnIndex < reelCycleCount.Count)
                        reelCycleCount[columnIndex]++;
                });
        }

        if (spinTweens.Count <= columnIndex)
            spinTweens.Add(cycleTween);
        else
            spinTweens[columnIndex] = cycleTween;

        ApplyCurrentSpinSpeedToReel(columnIndex);
    }

    internal void OnSpinSpeedChanged(SpinSpeed speed)
    {
        if (!isSpinning) return;

        if (speed == SpinSpeed.QuickSpin)
        {
            // Quick/Skip never uses anticipation. Its active wait coroutine will
            // see this mode on the next frame and continue straight to landing.
            StopAllScatterAnticipationVisuals();
        }

        for (int reelIndex = 0; reelIndex < reelCycleBaseDurations.Length; reelIndex++)
        {
            ApplyCurrentSpinSpeedToReel(reelIndex);
        }
    }

    private void ApplyCurrentSpinSpeedToReel(int reelIndex)
    {
        if (reelIndex < 0 || reelIndex >= reelCycleBaseDurations.Length ||
            reelIndex >= spinTweens.Count)
            return;

        Tween reelTween = spinTweens[reelIndex];
        float baseCycleDuration = reelCycleBaseDurations[reelIndex];
        if (baseCycleDuration <= 0f || reelTween == null || !reelTween.IsActive())
            return;

        SpinSpeed speed = gameManager != null
            ? gameManager.currentSpinSpeed
            : SpinSpeed.Normal;
        float targetCycleDuration = GetCycleDurationForSpeed(speed);
        float targetTimeScale = baseCycleDuration / Mathf.Max(0.01f, targetCycleDuration);

        if (speed != SpinSpeed.QuickSpin && reelIsAnticipating[reelIndex])
        {
            targetTimeScale *= Mathf.Max(1f, scatterAnticipationSpeedMultiplier);
        }

        reelTween.timeScale = targetTimeScale;
    }

    private float GetCycleDurationForSpeed(SpinSpeed speed)
    {
        switch (speed)
        {
            case SpinSpeed.Turbo:
                return normalSpinCycleDuration / Mathf.Max(0.01f, turboSpinSpeedMultiplier);
            case SpinSpeed.QuickSpin:
                return quickSpinCycleDuration;
            default:
                return normalSpinCycleDuration;
        }
    }

    #endregion

    #region Stop Spin

    internal void StopSpin(List<List<int>> resultMatrix, System.Action onComplete)
    {
        if (!isSpinning)
        {
            currentDisplayMatrix = resultMatrix;
            for (int col = 0; col < 5; col++)
            {
                SetResultSymbols(col, resultMatrix[col]);
                SetAnimationColumnVisible(col, false);
            }
            onComplete?.Invoke();
            return;
        }

        StartCoroutine(StopSpinSequence(resultMatrix, onComplete, false, false));
    }

    internal void StopSpinTogether(List<List<int>> resultMatrix, System.Action onComplete)
    {
        if (!isSpinning)
        {
            currentDisplayMatrix = resultMatrix;
            for (int col = 0; col < 5; col++)
            {
                SetResultSymbols(col, resultMatrix[col]);
                SetAnimationColumnVisible(col, false);
            }
            onComplete?.Invoke();
            return;
        }

        StartCoroutine(StopSpinSequence(resultMatrix, onComplete, false, true));
    }

    private IEnumerator StopSpinSequence(
        List<List<int>> resultMatrix,
        System.Action onComplete,
        bool isQuickStop,
        bool stopTogether)
    {
        currentDisplayMatrix = resultMatrix;
        int requiredSpinCycles = (stopTogether || !isQuickStop) ? 0 : 1;

        while (requiredSpinCycles > 0)
        {
            bool allReelsReady = true;
            for (int col = 0; col < 5; col++)
            {
                if (reelCycleCount[col] < requiredSpinCycles)
                {
                    allReelsReady = false;
                    break;
                }
            }

            if (allReelsReady) break;
            yield return null;
        }

        // Normal and Turbo use their own fixed reel-stop cadence. Quick/Skip
        // and a manual Stop land all reels together.
        float stagger = (isQuickStop || stopTogether) ? 0f : reelStopStagger;
        bool useFixedNormalStopCadence = !isQuickStop && !stopTogether &&
            gameManager != null &&
            gameManager.currentSpinSpeed == SpinSpeed.Normal;
        bool useFixedTurboStopCadence = !isQuickStop && !stopTogether &&
            gameManager != null &&
            gameManager.currentSpinSpeed == SpinSpeed.Turbo;

        if (useFixedNormalStopCadence)
            stagger = NormalReelStopStagger;
        else if (useFixedTurboStopCadence)
            stagger = TurboReelStopStagger;

        int completedReels = 0;
        int stoppedScatterCount = 0;
        float nextReelDelay = 0f;

        for (int col = 0; col < 5; col++)
        {
            if (col > 0)
            {
                nextReelDelay += stagger;
            }

            bool shouldAnticipate = !isQuickStop && !stopTogether &&
                stoppedScatterCount == ScatterCountForAnticipation;
            float anticipationDuration = shouldAnticipate
                ? scatterAnticipationDuration
                : 0f;
            StartCoroutine(StopSingleReel(
                col,
                resultMatrix[col],
                nextReelDelay,
                anticipationDuration,
                isQuickStop,
                () => completedReels++));

            nextReelDelay += anticipationDuration;
            stoppedScatterCount += CountScatterSymbols(resultMatrix[col]);
        }

        yield return new WaitUntil(() => completedReels >= 5);

        isSpinning = false;

        onComplete?.Invoke();
    }

    private IEnumerator StopSingleReel(
        int columnIndex,
        List<int> targetSymbols,
        float delay,
        float anticipationDuration,
        bool isQuickStop,
        System.Action onLandingComplete)
    {
        if (delay > 0)
        {
            float elapsedDelay = 0f;
            while (elapsedDelay < delay && !IsQuickSpinSelected())
            {
                elapsedDelay += Time.deltaTime;
                yield return null;
            }
        }

        if (anticipationDuration > 0f)
        {
            yield return PlayScatterAnticipation(columnIndex, anticipationDuration);
        }

        if (columnIndex < spinTweens.Count && spinTweens[columnIndex] != null)
        {
            spinTweens[columnIndex].Kill();
        }
        reelCycleBaseDurations[columnIndex] = 0f;
        reelIsAnticipating[columnIndex] = false;

        RectTransform slotRect = GetReelRectTransform(columnIndex);
        Transform slotTransform = reelTransforms[columnIndex];
        float restingY = GetReelRestingY(columnIndex);

        if (slotRect != null) slotRect.DOKill();
        else if (slotTransform != null) slotTransform.DOKill();

        SetResultSymbols(columnIndex, targetSymbols);
        SetAnimationColumnVisible(columnIndex, false);

        bool quick = isQuickStop || IsQuickSpinSelected();
        float overshoot = quick ? quickStopOvershoot : stopOvershootDistance;
        float overshootDur = quick ? quickStopDuration * 0.3f : Mathf.Max(0.05f, stopOvershootDuration);
        float settleDur = quick ? quickStopDuration * 0.7f : (reelLandingDuration > 0f ? reelLandingDuration : 0.25f);
        Ease settleEase = quick ? Ease.InOutQuad : Ease.OutBack;

        Sequence stopSeq = DOTween.Sequence();
        if (slotRect != null)
        {
            slotRect.anchoredPosition = new Vector2(slotRect.anchoredPosition.x, restingY);
            if (overshoot > 0f)
            {
                stopSeq.Append(slotRect.DOAnchorPosY(restingY - overshoot, overshootDur).SetEase(Ease.OutQuad));
            }
            stopSeq.Append(slotRect.DOAnchorPosY(restingY, settleDur).SetEase(settleEase));
        }
        else if (slotTransform != null)
        {
            slotTransform.localPosition = new Vector3(slotTransform.localPosition.x, restingY, 0f);
            if (overshoot > 0f)
            {
                stopSeq.Append(slotTransform.DOLocalMoveY(restingY - overshoot, overshootDur).SetEase(Ease.OutQuad));
            }
            stopSeq.Append(slotTransform.DOLocalMoveY(restingY, settleDur).SetEase(settleEase));
        }

        spinTweens[columnIndex] = stopSeq;
        yield return stopSeq.WaitForCompletion();

        // Guarantee exact resting position even if tween was interrupted.
        if (slotRect != null)
        {
            slotRect.anchoredPosition = new Vector2(slotRect.anchoredPosition.x, restingY);
        }
        else if (slotTransform != null)
        {
            slotTransform.localPosition = new Vector3(slotTransform.localPosition.x, restingY, 0f);
        }

        // Synchronize the audio impact with the visual landing.
        if (columnIndex == reelTransforms.Length - 1)
        {
            AudioManager.Instance?.StopSpinningReel();
        }
        AudioManager.Instance?.PlayReelStop();

        int freeGamesId = gameManager?.gameConfig?.freeGamesSymbolId ?? (gameManager?.gameConfig?.scatterSymbolId ?? -1);
        int wheelBonusId = gameManager?.gameConfig?.wheelBonusSymbolId ?? -1;
        if (targetSymbols != null &&
            ((freeGamesId >= 0 && targetSymbols.Contains(freeGamesId)) ||
             (wheelBonusId >= 0 && targetSymbols.Contains(wheelBonusId))))
        {
            AudioManager.Instance?.PlayScatterInReel();
        }

        onLandingComplete?.Invoke();
    }

    private int CountScatterSymbols(IReadOnlyList<int> symbols)
    {
        int scatterSymbolId = gameManager?.gameConfig?.freeGamesSymbolId ?? (gameManager?.gameConfig?.scatterSymbolId ?? -1);
        if (scatterSymbolId < 0 || symbols == null) return 0;

        int scatterCount = 0;
        int visibleRowCount = Mathf.Min(3, symbols.Count);
        for (int row = 0; row < visibleRowCount; row++)
        {
            if (symbols[row] == scatterSymbolId)
            {
                scatterCount++;
            }
        }
        return scatterCount;
    }

    private IEnumerator PlayScatterAnticipation(int reelIndex, float duration)
    {
        if (duration <= 0f || reelIndex <= 0 || reelIndex >= 5 || IsQuickSpinSelected())
            yield break;

        reelIsAnticipating[reelIndex] = true;
        ApplyCurrentSpinSpeedToReel(reelIndex);

        GameObject anticipationVisual = GetScatterAnticipationVisual(reelIndex);
        ImageAnimation anticipationAnimation = anticipationVisual != null
            ? anticipationVisual.GetComponent<ImageAnimation>()
            : null;
        if (anticipationVisual != null)
        {
            anticipationVisual.SetActive(true);
            if (anticipationAnimation != null)
            {
                anticipationAnimation.doLoopAnimation = true;
                anticipationAnimation.StopAnimation();
                anticipationAnimation.StartAnimation();
            }
        }

        AudioManager.Instance?.PlayReelTension();

        float elapsed = 0f;
        float fadeDuration = Mathf.Min(scatterAnticipationSoundFadeDuration, duration);
        bool fadeStarted = false;
        while (elapsed < duration && reelIsAnticipating[reelIndex] && !IsQuickSpinSelected())
        {
            float remaining = duration - elapsed;
            if (!fadeStarted && fadeDuration > 0f && remaining <= fadeDuration)
            {
                fadeStarted = true;
                AudioManager.Instance?.FadeOutReelTension(fadeDuration);
            }

            elapsed += Time.unscaledDeltaTime;
            yield return null;
        }

        StopScatterAnticipationVisual(reelIndex);
        AudioManager.Instance?.StopReelTension();
        reelIsAnticipating[reelIndex] = false;
        ApplyCurrentSpinSpeedToReel(reelIndex);
    }

    private bool IsQuickSpinSelected()
    {
        return gameManager != null && gameManager.currentSpinSpeed == SpinSpeed.QuickSpin;
    }

    private GameObject GetScatterAnticipationVisual(int reelIndex)
    {
        int anticipationIndex = reelIndex - 1;
        return scatterAnticipationObjects != null &&
            anticipationIndex >= 0 && anticipationIndex < scatterAnticipationObjects.Length
                ? scatterAnticipationObjects[anticipationIndex]
                : null;
    }

    private void StopScatterAnticipationVisual(int reelIndex)
    {
        GameObject anticipationVisual = GetScatterAnticipationVisual(reelIndex);
        if (anticipationVisual == null) return;

        ImageAnimation animation = anticipationVisual.GetComponent<ImageAnimation>();
        if (animation != null)
        {
            animation.doLoopAnimation = false;
            animation.StopAnimation();
        }
        anticipationVisual.SetActive(false);
    }

    private void StopAllScatterAnticipationVisuals()
    {
        AudioManager.Instance?.StopReelTension();

        for (int reelIndex = 0; reelIndex < reelIsAnticipating.Length; reelIndex++)
        {
            reelIsAnticipating[reelIndex] = false;
        }

        if (scatterAnticipationObjects == null) return;

        for (int index = 0; index < scatterAnticipationObjects.Length; index++)
        {
            StopScatterAnticipationVisual(index + 1);
        }
    }

    private void GetFullStripBounds(int columnIndex, out float startOffsetY, out float endOffsetY)
    {
        float pitch = GetSymbolPitch(columnIndex);
        if (pitch <= 0f)
            pitch = Mathf.Max(1f, symbolHeight);

        if (reelImagesList != null && columnIndex >= 0 && columnIndex < reelImagesList.Count &&
            reelImagesList[columnIndex]?.images != null)
        {
            int stripCount = reelImagesList[columnIndex].images.Count;
            int rowCount = (gameManager != null && gameManager.gameConfig != null) ? gameManager.gameConfig.rowCount : 3;
            int bufferAboveCount = GetVisibleStartIndex(stripCount, rowCount);
            int bufferBelowCount = Mathf.Max(0, stripCount - (bufferAboveCount + rowCount));

            startOffsetY = bufferBelowCount * pitch;
            endOffsetY = -bufferAboveCount * pitch;
            return;
        }

        float travel = GetAlignedSpinTravel(columnIndex);
        startOffsetY = 0f;
        endOffsetY = -travel;
    }

    private float GetAlignedSpinTravel(int columnIndex)
    {
        float pitch = GetSymbolPitch(columnIndex);
        if (pitch <= 0f)
            pitch = Mathf.Max(1f, symbolHeight);

        float requestedTravel = Mathf.Max(pitch, spinTravelDistance);

        // Clamp one-way downward travel to the available buffer symbols above the
        // visible 3-row window so the strip never pulls past the mask.
        if (reelImagesList != null && columnIndex >= 0 && columnIndex < reelImagesList.Count &&
            reelImagesList[columnIndex]?.images != null)
        {
            int stripCount = reelImagesList[columnIndex].images.Count;
            int bufferAboveCount = Mathf.Max(1, (stripCount - 3) / 2);
            float maxSafeTravel = bufferAboveCount * pitch;
            requestedTravel = Mathf.Min(requestedTravel, maxSafeTravel);
        }

        float alignedTravel = Mathf.Round(requestedTravel / pitch) * pitch;
        return Mathf.Max(pitch, alignedTravel);
    }

    private float GetSymbolPitch(int columnIndex)
    {
        if (reelImagesList == null || columnIndex < 0 || columnIndex >= reelImagesList.Count)
            return 0f;

        List<Image> images = reelImagesList[columnIndex]?.images;
        if (images == null || images.Count < 2)
            return 0f;

        RectTransform first = images[0] != null ? images[0].rectTransform : null;
        RectTransform second = images[1] != null ? images[1].rectTransform : null;
        if (first == null || second == null)
            return 0f;

        return Mathf.Abs(first.anchoredPosition.y - second.anchoredPosition.y);
    }

    #endregion

    #region Quick Spin

    internal void QuickStop(List<List<int>> resultMatrix, System.Action onComplete = null)
    {
        if (!isSpinning)
        {
            currentDisplayMatrix = resultMatrix;
            for (int col = 0; col < 5; col++)
            {
                if (col < reelTransforms.Length)
                {
                    SetResultSymbols(col, resultMatrix[col]);
                    SetAnimationColumnVisible(col, false);
                    RectTransform slotRect = GetReelRectTransform(col);
                    float restingY = GetReelRestingY(col);
                    if (slotRect != null)
                    {
                        slotRect.anchoredPosition = new Vector2(slotRect.anchoredPosition.x, restingY);
                    }
                    else
                    {
                        reelTransforms[col].localPosition = new Vector3(
                            reelTransforms[col].localPosition.x,
                            restingY,
                            0
                        );
                    }
                }
            }
            
            onComplete?.Invoke();
            return;
        }

        StartCoroutine(StopSpinSequence(resultMatrix, onComplete, true, false));
    }

    #endregion

    #region Stop Symbol Animations

    internal void AnimateAllScatters(int loopCount)
    {
        int actualScatterId = gameManager?.gameConfig != null
            ? gameManager.gameConfig.freeGamesSymbolId
            : -1;
        if (actualScatterId < 0 && gameManager?.gameConfig != null)
        {
            actualScatterId = gameManager.gameConfig.scatterSymbolId;
        }
        AnimateSymbolsById(actualScatterId, loopCount);
    }

    internal void AnimateSymbolsById(int symbolId, int loopCount)
    {
        if (currentDisplayMatrix == null || symbolId < 0) return;

        // Clear any individual hit animations before starting the collective one
        KillWinTweens();

        for (int col = 0; col < 5; col++)
        {
            for (int row = 0; row < currentDisplayMatrix[col].Count; row++)
            {
                if (currentDisplayMatrix[col][row] == symbolId)
                {
                    AnimateSymbolSingleLoop(col, row, loopCount);
                }
            }
        }
    }

    private void AnimateSymbolSingleLoop(int column, int row, int loopCount = 1)
    {
        Image symbolImage = GetNormalResultImage(column, row);
        if (symbolImage == null) return;

        if (currentDisplayMatrix == null || column >= currentDisplayMatrix.Count || row >= currentDisplayMatrix[column].Count)
            return;

        int symbolId = currentDisplayMatrix[column][row];
        SkeletonDataAsset spineAsset = GetSymbolSpineAsset(symbolId);
        SpineAnimController spineController = GetSpineController(column, row);

        if (spineAsset != null && spineController != null)
        {
            spineController.SetSkeletonData(spineAsset, GetSymbolSpineAnimName(symbolId));
            Sequence spineSeq = DOTween.Sequence();
            spineSeq.AppendCallback(() =>
            {
                SetNormalResultVisible(column, row, false);
                spineController.gameObject.SetActive(true);
                spineController.Play(true);
            });
            spineSeq.AppendInterval(winSymbolLoopDuration * loopCount);
            spineSeq.AppendCallback(() =>
            {
                if (spineController != null)
                {
                    spineController.Stop();
                    spineController.gameObject.SetActive(false);
                }
                SetNormalResultVisible(column, row, true);
            });
            winTweens.Add(spineSeq);
            return;
        }

        var animGO = GetAnimationObject(column, row);
        if (animGO == null) return;

        ImageAnimation imageAnim = animGO.GetComponent<ImageAnimation>();
        if (imageAnim == null) return;

        if (symbolId < 0 || symbolId >= animationSpriteArrays.Length) return;

        List<Sprite> animSprites = animationSpriteArrays[symbolId];
        if (animSprites == null || animSprites.Count == 0) return;

        imageAnim.textureArray = animSprites;
        imageAnim.SetLoopDuration(winSymbolLoopDuration);
        imageAnim.doLoopAnimation = true;

        Sequence seq = DOTween.Sequence();
        
        seq.AppendCallback(() => {
            SetNormalResultVisible(column, row, false);
            animGO.SetActive(true);
            imageAnim.StartAnimation();
        });

        seq.AppendInterval(winSymbolLoopDuration * loopCount);

        seq.AppendCallback(() => {
            if (imageAnim != null)
            {
                imageAnim.doLoopAnimation = false;
                imageAnim.StopAnimation();
            }
            if (animGO != null) animGO.SetActive(false);
            SetNormalResultVisible(column, row, true);
        });

        winTweens.Add(seq);
    }

    #endregion

    #region Win Line Animation

    internal void ShowWinLineAnimation(List<WinLine> winLines, System.Action onComplete)
    {
        // The first phase is the total-win presentation, so line artwork and
        // individual line amounts must start hidden.
        HideWinLinePresentation();

        if (winLines == null || winLines.Count == 0)
        {
            onComplete?.Invoke();
            return;
        }

        KillWinTweens();
        winAnimationCoroutine = StartCoroutine(PlayTwoPhaseWinLines(winLines, onComplete));
    }

    private IEnumerator PlayTwoPhaseWinLines(List<WinLine> winLines, System.Action onComplete)
    {
        const int multipleWinLineLoopCount = 2;
        const int winLinePresentationPassCount = 2;

        // ==========================================
        // PHASE 1: Show all winning icons at once
        // ==========================================
        HashSet<int> allWinPositions = new HashSet<int>();
        foreach (var winLine in winLines)
        {
            if (winLine.positions != null)
            {
                foreach (int flatIndex in winLine.positions)
                {
                    allWinPositions.Add(flatIndex);
                }
            }
        }

        Debug.Log($"[PlayTwoPhaseWinLines] Phase 1: Showing all {allWinPositions.Count} winning icons at once for {winLines.Count} win lines");

        // A free-spin trigger has another screen waiting after the win display.
        // Keep this animation finite, clean it up before invoking the callback,
        // and never enter the ordinary repeating win-line presentation.
        bool hasFreeSpinTrigger = gameManager != null &&
            gameManager.lastResult != null &&
            gameManager.lastResult.freeSpinData != null &&
            gameManager.lastResult.freeSpinData.isTriggered;

        if (hasFreeSpinTrigger)
        {
            yield return AnimateWinPositions(
                allWinPositions,
                1,
                false,
                null);

            HideAllWinLineTexts();
            KillWinTweens(false);
            winAnimationCoroutine = null;

            Debug.Log("[PlayTwoPhaseWinLines] Free-spin trigger animation complete. Continuing game flow.");
            onComplete?.Invoke();
            yield break;
        }

        List<WinLine> displayWinLines = new List<WinLine>();
        foreach (WinLine winLine in winLines)
        {
            if (winLine.positions != null && winLine.positions.Count > 0)
                displayWinLines.Add(winLine);
        }

        // Preserve the initial all-wins presentation for two complete symbol
        // loops before moving into the individual winning-line sequence.
        yield return AnimateWinPositions(
            allWinPositions,
            multipleWinLineLoopCount,
            false,
            null);

        HideAllWinLineTexts();
        HideWinLinePresentation();

        // Invoke onComplete immediately after Phase 1 so game logic (Free Spins / Autoplay / Win complete) can proceed
        onComplete?.Invoke();

        // Skip Phase 2 while the server-authoritative free-spin trigger is being processed.
        bool hasSpecialFeature = gameManager != null && gameManager.lastResult != null &&
            gameManager.lastResult.freeSpinData != null &&
            gameManager.lastResult.freeSpinData.isTriggered;

        bool skipPhase2 = (gameManager != null && (gameManager.isInFreeSpins || gameManager.isAutoPlaying)) || hasSpecialFeature;
        if (skipPhase2)
        {
            KillWinTweens(false);
            yield break;
        }

        if (displayWinLines.Count == 0)
        {
            KillWinTweens(false);
            yield break;
        }

        // ==========================================
        // PHASE 2: Keep one continuous winning-line sequence. The first two
        // passes include line artwork and payout text; later passes keep the
        // same symbol/WinBox order with that presentation hidden.
        // ==========================================
        int completedPresentationPasses = 0;
        while (true)
        {
            bool showLinePresentation = completedPresentationPasses < winLinePresentationPassCount;

            for (int lineIndex = 0; lineIndex < displayWinLines.Count; lineIndex++)
            {
                WinLine winLine = displayWinLines[lineIndex];
                HideAllWinLineTexts();
                HideWinLinePresentation();

                if (showLinePresentation)
                {
                    ShowWinLinePresentation(winLine);
                }

                yield return AnimateWinPositions(
                    winLine.positions,
                    multipleWinLineLoopCount,
                    false,
                    null);
            }

            if (showLinePresentation)
            {
                completedPresentationPasses++;
                if (completedPresentationPasses >= winLinePresentationPassCount)
                {
                    HideAllWinLineTexts();
                    HideWinLinePresentation();
                }
            }
        }
    }

    private IEnumerator AnimateWinPositions(
        IEnumerable<int> flatPositions,
        int loopCountTarget,
        bool continueUntilNextSpin = false,
        System.Action onInitialLoopsComplete = null,
        ISet<int> positionsToKeepActive = null)
    {
        if (flatPositions == null) yield break;

        int rowLimit = (gameManager != null && gameManager.gameConfig != null) ? gameManager.gameConfig.rowCount : 3;
        loopCountTarget = Mathf.Max(1, loopCountTarget);

        List<ImageAnimation> activeAnims = new List<ImageAnimation>();
        List<GameObject> activeAnimationObjects = new List<GameObject>();
        List<SpineAnimController> activeSpineControllers = new List<SpineAnimController>();
        List<Vector2Int> activePositions = new List<Vector2Int>();
        List<int> activeFlatIndices = new List<int>();
        List<List<ImageAnimation>> activeWinBoxAnimations = new List<List<ImageAnimation>>();

        List<Vector2Int> spinePositions = new List<Vector2Int>();
        List<int> spineFlatIndices = new List<int>();

        foreach (int flatIndex in flatPositions)
        {
            int row = flatIndex / 5;
            int col = flatIndex % 5;

            if (col < 0 || col >= 5 || row < 0 || row >= rowLimit) continue;

            Image symbolImage = GetNormalResultImage(col, row);
            if (symbolImage == null) continue;

            if (col >= currentDisplayMatrix.Count || row >= currentDisplayMatrix[col].Count) continue;
            int symbolId = currentDisplayMatrix[col][row];

            SkeletonDataAsset spineAsset = GetSymbolSpineAsset(symbolId);
            SpineAnimController spineController = GetSpineController(col, row);
            if (spineAsset != null && spineController != null)
            {
                spineController.SetSkeletonData(spineAsset, GetSymbolSpineAnimName(symbolId));
                activeSpineControllers.Add(spineController);
                spinePositions.Add(new Vector2Int(col, row));
                spineFlatIndices.Add(flatIndex);
                continue;
            }

            var animGO = GetAnimationObject(col, row);
            if (animGO == null) continue;

            ImageAnimation imageAnim = animGO.GetComponent<ImageAnimation>();
            if (imageAnim == null) continue;

            SynchronizeWinBoxLoop(animGO, imageAnim);

            if (symbolId < 0 || symbolId >= animationSpriteArrays.Length) continue;

            List<Sprite> animSprites = GetLoopingSymbolFrames(symbolId);
            if (animSprites == null || animSprites.Count == 0) continue;

            imageAnim.textureArray = animSprites;
            imageAnim.SetLoopDuration(winSymbolLoopDuration);
            imageAnim.doLoopAnimation = true;
            imageAnim.onLoopComplete = null;

            activeAnims.Add(imageAnim);
            activeAnimationObjects.Add(animGO);
            activePositions.Add(new Vector2Int(col, row));
            activeFlatIndices.Add(flatIndex);
            activeWinBoxAnimations.Add(GetWinBoxAnimations(animGO, imageAnim));
        }

        // Activate every position before advancing the shared clock so all
        // symbols and WinBoxes begin on the same rendered frame.
        for (int index = 0; index < activeSpineControllers.Count; index++)
        {
            Vector2Int position = spinePositions[index];
            SetNormalResultVisible(position.x, position.y, false);
            activeSpineControllers[index].gameObject.SetActive(true);
            activeSpineControllers[index].Play(true);
        }

        for (int index = 0; index < activeAnims.Count; index++)
        {
            Vector2Int position = activePositions[index];
            SetNormalResultVisible(position.x, position.y, false);
            activeAnimationObjects[index].SetActive(true);
        }

        if (activeAnims.Count > 0 || activeSpineControllers.Count > 0)
        {
            for (int index = 0; index < activeAnims.Count; index++)
            {
                activeAnims[index].BeginSynchronizedPlayback();
                foreach (ImageAnimation winBoxAnimation in activeWinBoxAnimations[index])
                {
                    winBoxAnimation.onLoopComplete = null;
                    winBoxAnimation.doLoopAnimation = true;
                    winBoxAnimation.BeginSynchronizedPlayback();
                }
            }

            float phaseDuration = winSymbolLoopDuration * loopCountTarget;
            float winBoxLoopDuration = winSymbolLoopDuration * 2f;
            float elapsedTime = 0f;

            while (elapsedTime < phaseDuration)
            {
                for (int index = 0; index < activeAnims.Count; index++)
                {
                    activeAnims[index].SetSynchronizedTime(elapsedTime, winSymbolLoopDuration);
                    foreach (ImageAnimation winBoxAnimation in activeWinBoxAnimations[index])
                    {
                        winBoxAnimation.SetSynchronizedTime(elapsedTime, winBoxLoopDuration);
                    }
                }

                yield return null;
                elapsedTime += Time.deltaTime;
            }

            // Put every animation on the exact shared boundary in the same frame.
            for (int index = 0; index < activeAnims.Count; index++)
            {
                activeAnims[index].SetSynchronizedTime(phaseDuration, winSymbolLoopDuration);
                foreach (ImageAnimation winBoxAnimation in activeWinBoxAnimations[index])
                {
                    winBoxAnimation.SetSynchronizedTime(phaseDuration, winBoxLoopDuration);
                }
            }
            elapsedTime = phaseDuration;

            onInitialLoopsComplete?.Invoke();

            if (continueUntilNextSpin)
            {
                while (true)
                {
                    yield return null;
                    elapsedTime += Time.deltaTime;

                    for (int index = 0; index < activeAnims.Count; index++)
                    {
                        activeAnims[index].SetSynchronizedTime(elapsedTime, winSymbolLoopDuration);
                        foreach (ImageAnimation winBoxAnimation in activeWinBoxAnimations[index])
                        {
                            winBoxAnimation.SetSynchronizedTime(elapsedTime, winBoxLoopDuration);
                        }
                    }
                }
            }

            // Stop the manual clock for every group together. Shared groups stay
            // visible on frame zero and are picked up by the next line immediately.
            for (int index = 0; index < activeAnims.Count; index++)
            {
                activeAnims[index].EndSynchronizedPlayback();
                foreach (ImageAnimation winBoxAnimation in activeWinBoxAnimations[index])
                {
                    winBoxAnimation.EndSynchronizedPlayback();
                }
            }

            for (int i = 0; i < activeSpineControllers.Count; i++)
            {
                if (positionsToKeepActive != null && positionsToKeepActive.Contains(spineFlatIndices[i]))
                    continue;

                activeSpineControllers[i].Stop();
                activeSpineControllers[i].gameObject.SetActive(false);

                Vector2Int position = spinePositions[i];
                SetNormalResultVisible(position.x, position.y, true);
            }

            for (int i = 0; i < activeAnims.Count; i++)
            {
                if (positionsToKeepActive != null && positionsToKeepActive.Contains(activeFlatIndices[i]))
                    continue;

                ImageAnimation imageAnim = activeAnims[i];
                imageAnim.onLoopComplete = null;
                imageAnim.doLoopAnimation = false;
                activeAnimationObjects[i].SetActive(false);
                imageAnim.StopAnimation();

                Vector2Int position = activePositions[i];
                SetNormalResultVisible(position.x, position.y, true);
            }
        }
        else
        {
            yield return new WaitForSeconds(winSymbolLoopDuration * loopCountTarget);
            onInitialLoopsComplete?.Invoke();
        }
    }

    private void ShowWinLineTextOnIcon(int col, int row, double winAmount)
    {
        Image symbolImage = GetNormalResultImage(col, row);
        if (symbolImage == null) return;

        Transform textTransform = symbolImage.transform.Find("WinLineText");
        if (textTransform != null)
        {
            var tmpText = textTransform.GetComponent<TMPro.TMP_Text>();
            if (tmpText != null)
            {
                tmpText.text = winAmount.ToString("0.###");
            }
            AnimateTextScaleAppear(textTransform);
        }
    }

    private void HideAllWinLineTexts()
    {
        for (int col = 0; col < 5; col++)
        {
            for (int row = 0; row < 3; row++)
            {
                Image image = GetNormalResultImage(col, row);
                if (image != null)
                {
                    Transform textTransform = image.transform.Find("WinLineText");
                    if (textTransform != null)
                    {
                        textTransform.DOKill();
                        textTransform.localScale = Vector3.one;
                        textTransform.gameObject.SetActive(false);
                    }
                }
            }
        }
    }

    private void ShowWinLinePresentation(WinLine winLine)
    {
        HideWinLinePresentation();
        if (winLine == null || winLine.positions == null || winLine.positions.Count == 0) return;

        // Server lineIndex is zero-based (0..29 for sl-lno). lineId < 0 is scatter/Rich Hits.
        int lineIndex = winLine.lineId;
        if (lineIndex >= 0 && lineIndex < winLineObjects.Count && winLineObjects[lineIndex] != null)
        {
            winLineObjects[lineIndex].SetActive(true);
        }

        int amountRow = lineIndex < 0 ? 1 : GetWinAmountRow(winLine);
        TMPro.TMP_Text amountText = amountRow switch
        {
            0 => winAmountTopText,
            1 => winAmountMidText,
            _ => winAmountBottomText
        };

        if (amountText != null)
        {
            amountText.text = winLine.winAmount.ToString(
                "0.###",
                System.Globalization.CultureInfo.InvariantCulture);
            amountText.gameObject.SetActive(true);
        }
    }

    private int GetWinAmountRow(WinLine winLine)
    {
        int centerReelIndex = gameManager != null && gameManager.gameConfig != null
            ? gameManager.gameConfig.reelCount / 2
            : 2;

        // Use the complete configured payline rather than only the winning
        // symbols. A partial win can stop before the centre reel, while its
        // line still crosses Top, Mid, or Bottom there.
        List<List<int>> paylines = gameManager?.gameConfig?.paylines;
        if (paylines != null &&
            winLine.lineId >= 0 && winLine.lineId < paylines.Count &&
            paylines[winLine.lineId] != null &&
            centerReelIndex >= 0 && centerReelIndex < paylines[winLine.lineId].Count)
        {
            return Mathf.Clamp(paylines[winLine.lineId][centerReelIndex], 0, 2);
        }

        // Safe fallback for incomplete configuration data.
        foreach (int flatIndex in winLine.positions)
        {
            if (flatIndex % 5 == centerReelIndex)
            {
                return Mathf.Clamp(flatIndex / 5, 0, 2);
            }
        }

        return Mathf.Clamp(winLine.positions[0] / 5, 0, 2);
    }

    private void HideWinLinePresentation()
    {
        if (winLineObjects != null)
        {
            foreach (GameObject lineObject in winLineObjects)
            {
                if (lineObject != null) lineObject.SetActive(false);
            }
        }

        if (winAmountTopText) winAmountTopText.gameObject.SetActive(false);
        if (winAmountMidText) winAmountMidText.gameObject.SetActive(false);
        if (winAmountBottomText) winAmountBottomText.gameObject.SetActive(false);
    }

    private void AnimateTextScaleAppear(Transform textTransform, float popScale = 1.2f, float durationUp = 0.15f, float durationDown = 0.10f)
    {
        if (textTransform == null) return;
        textTransform.DOKill();
        textTransform.localScale = Vector3.zero;
        textTransform.gameObject.SetActive(true);

        Sequence seq = DOTween.Sequence();
        seq.Append(textTransform.DOScale(popScale, durationUp).SetEase(Ease.OutQuad));
        seq.Append(textTransform.DOScale(1.0f, durationDown).SetEase(Ease.InQuad));
        winTweens.Add(seq);
    }
    private void ResetSymbolScale(int col, int row)
    {
        Image resultImage = GetNormalResultImage(col, row);
        if (resultImage != null)
        {
            resultImage.DOKill();
            resultImage.transform.localScale = Vector3.one;
            // Restore alpha to full opacity
            Color c = resultImage.color;
            resultImage.color = new Color(c.r, c.g, c.b, 1f);
        }

        // Also ensure the corresponding animation object is disabled
        var animGO = GetAnimationObject(col, row);
        if (animGO != null)
        {
            ImageAnimation imageAnim = animGO.GetComponent<ImageAnimation>();
            if (imageAnim != null)
            {
                if (imageAnim.rendererDelegate != null) imageAnim.rendererDelegate.DOKill();
                imageAnim.doLoopAnimation = false;
                imageAnim.StopAnimation();
            }
            if (resultImage != null && currentDisplayMatrix != null && col < currentDisplayMatrix.Count && row < currentDisplayMatrix[col].Count)
                resultImage.sprite = GetSymbolSprite(currentDisplayMatrix[col][row]);
            animGO.SetActive(false);
            SetNormalResultVisible(col, row, true);
        }
    }


    private void AnimateWinSymbol(int column, int row)
    {
        Image symbolImage = GetNormalResultImage(column, row);
        if (symbolImage == null)
        {
            Debug.LogError($"[AnimateWinSymbol] Result image is NULL at col: {column}, row: {row}");
            return;
        }



        // Get the animation GameObject for this position
        var animGO = GetAnimationObject(column, row);
        if (animGO == null)
        {
            Debug.LogError($"[AnimateWinSymbol] Animation GameObject is NULL at col: {column}, row: {row}");
            return;
        }

        // Get the ImageAnimation component
        ImageAnimation imageAnim = animGO.GetComponent<ImageAnimation>();
        if (imageAnim == null)
        {
            Debug.LogError($"[AnimateWinSymbol] ImageAnimation component not found on animation object at col: {column}, row: {row}");
            return;
        }

        // Get the current symbol ID at this position
        if (column >= currentDisplayMatrix.Count || row >= currentDisplayMatrix[column].Count)
        {
            Debug.LogError($"[AnimateWinSymbol] Invalid matrix position col: {column}, row: {row}");
            return;
        }

        int symbolId = currentDisplayMatrix[column][row];
        
        // Validate symbolId
        if (symbolId < 0 || symbolId >= animationSpriteArrays.Length)
        {
            Debug.LogError($"[AnimateWinSymbol] Invalid symbolId {symbolId} at col: {column}, row: {row}");
            return;
        }

        // Get the animation sprite array for this symbol
        List<Sprite> animSprites = animationSpriteArrays[symbolId];
        if (animSprites == null || animSprites.Count == 0)
        {
            return;
        }

        // Set the sprite array on the ImageAnimation component
        imageAnim.textureArray = animSprites;
        imageAnim.SetLoopDuration(winSymbolLoopDuration);
        imageAnim.doLoopAnimation = true;

        Sequence seq = DOTween.Sequence();
        
        seq.AppendCallback(() => {
            SetNormalResultVisible(column, row, false);
            animGO.SetActive(true);
        });

        if (winLineBoxToAnimationDelay > 0)
        {
            seq.AppendInterval(winLineBoxToAnimationDelay);
        }

        seq.AppendCallback(() => {
            imageAnim.StartAnimation();
        });

        int loopCount = (gameManager != null && (gameManager.isInFreeSpins || gameManager.isAutoPlaying)) ? 1 : winSymbolLoopCount;
        seq.AppendInterval(winSymbolLoopDuration * loopCount);

        seq.AppendCallback(() => {
            if (imageAnim != null)
            {
                imageAnim.doLoopAnimation = false;
                imageAnim.StopAnimation();
            }
            if (animGO != null) animGO.SetActive(false);
            SetNormalResultVisible(column, row, true);
        });

        winTweens.Add(seq);
    }

    private void KillWinTweens(bool stopCoroutine = true)
    {
        foreach (var tween in winTweens)
        {
            tween?.Kill();
        }
        winTweens.Clear();

        if (stopCoroutine && winAnimationCoroutine != null)
        {
            StopCoroutine(winAnimationCoroutine);
            winAnimationCoroutine = null;
        }

        if (stopCoroutine && loopingWinSymbolsCoroutine != null)
        {
            StopCoroutine(loopingWinSymbolsCoroutine);
            loopingWinSymbolsCoroutine = null;
        }

        // Stop all win animations and disable animation GameObjects
        if (slotAnimationImages != null)
        {
            foreach (ReelImages column in slotAnimationImages)
            {
                if (column?.images != null)
                {
                    foreach (Image animationImage in column.images)
                    {
                        GameObject animGO = animationImage != null ? animationImage.gameObject : null;
                        if (animGO != null)
                        {
                            ImageAnimation imageAnim = animGO.GetComponent<ImageAnimation>();
                            if (imageAnim != null)
                            {
                                imageAnim.onLoopComplete = null;
                                imageAnim.doLoopAnimation = false;
                                if (imageAnim.rendererDelegate != null)
                                {
                                    imageAnim.rendererDelegate.DOKill();
                                    Color ac = imageAnim.rendererDelegate.color;
                                    imageAnim.rendererDelegate.color = new Color(ac.r, ac.g, ac.b, 1f);
                                }
                            }
                            animGO.SetActive(false);
                            imageAnim?.StopAnimation();
                        }
                    }
                }
            }
        }

        HideAllWinLineTexts();
        HideWinLinePresentation();

        // Restore the normal result cells that may have been hidden while their
        // matching SlotAnimHolder animation was playing.
        for (int col = 0; col < 5; col++)
        {
            for (int row = 0; row < 3; row++)
            {
                Image image = GetNormalResultImage(col, row);
                if (image != null)
                {
                    image.DOKill();
                    image.transform.localScale = Vector3.one;
                    if (currentDisplayMatrix != null && col < currentDisplayMatrix.Count && row < currentDisplayMatrix[col].Count)
                        image.sprite = GetSymbolSprite(currentDisplayMatrix[col][row]);
                    Color c = image.color;
                    image.color = new Color(c.r, c.g, c.b, 1f);
                    image.gameObject.SetActive(true);
                }
            }
        }
    }

    #endregion


    
    internal List<List<int>> GetCurrentDisplayMatrix()
    {
        return currentDisplayMatrix;
    }

    internal bool IsSpinning()
    {
        return isSpinning;
    }

    internal float GetQuickSpinRotationDuration()
    {
        return Mathf.Max(0.01f, quickSpinCycleDuration);
    }


    private void KillAllTweens()
    {
        StopAllScatterAnticipationVisuals();

        foreach (var tween in spinTweens)
        {
            tween?.Kill();
        }
        spinTweens.Clear();

        for (int reelIndex = 0; reelIndex < reelCycleBaseDurations.Length; reelIndex++)
        {
            reelCycleBaseDurations[reelIndex] = 0f;
        }

        KillWinTweens();
    }

    #region Cleanup

    private void OnDestroy()
    {
        KillAllTweens();
    }

    #endregion
}

[System.Serializable]
public class ReelImages
{
    public List<Image> images = new List<Image>(16);
}

[System.Serializable]
public class ReelSpineControllers
{
    public List<SpineAnimController> controllers = new List<SpineAnimController>(3);
}
