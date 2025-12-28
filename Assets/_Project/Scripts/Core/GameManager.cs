using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class GameManager : MonoBehaviour
{
    [Header("Data")]
    [SerializeField] private CardDatabase cardDatabase;

    [Header("UI")]
    [SerializeField] private HandUI playerHandUI;
    [SerializeField] private HandUI opponentHandUI;
    [SerializeField] private Button playCardButton;
    [SerializeField] private CardView cardViewPrefab;

    [Header("Top Buttons")]
    [SerializeField] private Button restartGameButton;
    [SerializeField] private Button menuButton;

    [Header("Center Pile")]
    [SerializeField] private Transform centerPile;

    [Header("Round UI")]
    [SerializeField] private TMP_Text tableTypeText;
    [SerializeField] private TMP_Text statusText;
    [SerializeField] private Button liarButton;

    [Header("Pile Look")]
    [SerializeField] private int maxVisiblePileCards = 10;
    [SerializeField] private float pileScatterX = 60f;
    [SerializeField] private float pileScatterY = 22f;
    [SerializeField] private float pileRotMax = 12f;
    [SerializeField] private float pileTightenFactor = 0.90f;
    [SerializeField] private float pileCardScale = 0.95f;

    [Header("Animation")]
    [SerializeField] private float flyDuration = 0.25f;

    private DeckService deck;

    private List<CardDefinition> playerHand = new List<CardDefinition>();
    private List<CardDefinition> opponentHand = new List<CardDefinition>();

    private readonly List<CardView> selectedViews = new List<CardView>(3);

    private readonly Dictionary<CardView, Vector2> baseAnchoredPos = new Dictionary<CardView, Vector2>();
    private readonly Dictionary<CardView, Vector3> baseScale = new Dictionary<CardView, Vector3>();

    private readonly List<CardView> pileViews = new List<CardView>();

    [SerializeField] private ShuffleAnimator shuffleAnimator;

    [Header("Deal Animation")]
    [SerializeField] private RectTransform deckSpawnPoint;
    [SerializeField] private float dealFlyDuration = 0.25f;

    private TableType currentTableType;

    private List<CardDefinition> lastPlayedCards = new List<CardDefinition>();
    private bool lastPlayWasByPlayer = false;
    private PlayClaim lastClaim;

    [Header("Lives")]
    [SerializeField] private int maxLives = 3;
    [SerializeField] private LivesUI playerLivesUI;
    [SerializeField] private LivesUI opponentLivesUI;

    private int playerLives;
    private int opponentLives;

    [Header("Game Over UI")]
    [SerializeField] private GameObject gameOverPanel;
    [SerializeField] private TMP_Text gameOverText;
    [SerializeField] private Button restartButton;
    [SerializeField] private Button menuButton2;

    private bool gameOver = false;

    [Header("Bot Settings")]
    [SerializeField] private float botBluffChance = 0.35f;
    [SerializeField] private float botLiarBaseChance = 0.25f;
    [SerializeField] private int tableCardCopies = 6;
    [SerializeField] private int jokerCopies = 2;

    [Header("Result Popup")]
    [SerializeField] private ResultPopupUI resultPopup;

    // State Machine
    private GameFlowState state = GameFlowState.None;

    private readonly List<CardView> lastPlayedViews = new List<CardView>();

    [Header("Reveal UI")]
    [SerializeField] private GameObject revealOverlay;
    [SerializeField] private RectTransform revealAnchor;

    [SerializeField] private float revealScale = 1.25f;
    [SerializeField] private float revealSpacing = 220f;
    [SerializeField] private float revealAnimDuration = 0.18f;
    [SerializeField] private float revealHoldTime = 0.9f;


    private IEnumerator Start()
    {
        // ConfirmDialog UIDocument'i aktif et (kapali gelebilir)
        var confirmDialog = FindAnyObjectByType<ConfirmDialogUIToolkit>(FindObjectsInactive.Include);
        if (confirmDialog != null)
            confirmDialog.gameObject.SetActive(true);

        // Game Over panelini kapat
        gameOverPanel.SetActive(false);

        // Canlari baslat
        playerLives = maxLives;
        opponentLives = maxLives;

        playerLivesUI.Build(maxLives);
        opponentLivesUI.Build(maxLives);

        RefreshLivesUI();

        playCardButton.onClick.AddListener(OnPlayPressed);
        liarButton.onClick.AddListener(OnLiarPressed);
        
        // Opsiyonel: QuickMenu varsa bu buton olmayabilir
        if (restartGameButton != null)
            restartGameButton.onClick.AddListener(OnRestartGamePressed);

        // Kart tiklamalarini dinle
        playerHandUI.CardClicked += OnPlayerCardClicked;

        // Transition bitmeden round baslatma
        if (SceneTransition.I != null)
            yield return SceneTransition.I.WaitUntilFinished();

        StartNewRound();
    }

    private void SetState(GameFlowState s)
    {
        state = s;

        // Player hem PlayerSelecting hem AwaitingPlayerLiarDecision'da kart secebilir
        bool playerCanSelect = (state == GameFlowState.PlayerSelecting || state == GameFlowState.AwaitingPlayerLiarDecision);

        // Play: secili kart varsa ve player secebiliyorsa
        bool canPressPlay = playerCanSelect && selectedViews.Count > 0;

        // LIAR: playerCanSelect iken, son hamle rakibe aitse basilabilsin
        bool canPressLiar = playerCanSelect && lastPlayedCards != null && lastPlayedCards.Count > 0 && !lastPlayWasByPlayer;

        playCardButton.interactable = canPressPlay;
        liarButton.interactable = canPressLiar;

        // Menu: animasyon yokken serbest
        bool busy = (state == GameFlowState.Dealing ||
                     state == GameFlowState.PlayerAnimatingPlay ||
                     state == GameFlowState.BotThinking ||
                     state == GameFlowState.BotAnimatingPlay ||
                     state == GameFlowState.ResolvingLiar);

        menuButton.interactable = !busy;
    }

    private void RefreshLivesUI()
    {
        playerLivesUI.SetLives(playerLives);
        opponentLivesUI.SetLives(opponentLives);
    }

    private void RestartGame()
    {
        gameOver = false;
        gameOverPanel.SetActive(false);

        playerLives = maxLives;
        opponentLives = maxLives;
        RefreshLivesUI();

        StartNewRound();
    }

    // QuickMenu ve diger yerlerden cagrilabilir
    public void RestartGamePublic()
    {
        RestartGame();
    }

    public void StartNewRound()
    {
        if (gameOver) return;
        StartCoroutine(RoundRoutine());
    }

    private IEnumerator RoundRoutine()
    {
        SetState(GameFlowState.Dealing);

        if (shuffleAnimator != null)
            yield return shuffleAnimator.Play();

        // deck + deal
        deck = new DeckService();
        deck.BuildStandardDeck(cardDatabase);
        deck.Shuffle();

        playerHand = deck.DrawMany(5);
        opponentHand = deck.DrawMany(5);

        // pile'i temizle
        ClearPile();

        PickNewTableType();

        selectedViews.Clear();

        yield return DealHandsAnimated(playerHand, opponentHand);

        statusText.text = "Your turn.";
        SetState(GameFlowState.PlayerSelecting);
    }

    private void ClearPile()
    {
        for (int i = 0; i < pileViews.Count; i++)
        {
            if (pileViews[i] != null)
                Destroy(pileViews[i].gameObject);
        }
        pileViews.Clear();

        for (int i = centerPile.childCount - 1; i >= 0; i--)
            Destroy(centerPile.GetChild(i).gameObject);
    }

    private IEnumerator CacheBaseTransformsNextFrame()
    {
        yield return null;

        baseAnchoredPos.Clear();
        baseScale.Clear();

        foreach (var view in playerHandUI.GetSpawnedViews())
        {
            if (view == null) continue;
            var rt = view.GetComponent<RectTransform>();
            baseAnchoredPos[view] = rt.anchoredPosition;
            baseScale[view] = rt.localScale;
        }
    }

    private void OnPlayerCardClicked(CardView view)
    {
        // Player hem PlayerSelecting hem AwaitingPlayerLiarDecision'da kart secebilir
        if (state != GameFlowState.PlayerSelecting && state != GameFlowState.AwaitingPlayerLiarDecision) return;
        if (view == null) return;

        if (selectedViews.Contains(view))
        {
            Deselect(view);
            selectedViews.Remove(view);
            SetState(state); // butonlari guncelle (mevcut state'i koru)
            return;
        }

        if (selectedViews.Count >= 3)
            return;

        selectedViews.Add(view);
        Select(view);

        SetState(state); // butonlari guncelle (mevcut state'i koru)
    }

    private void Select(CardView view)
    {
        var rt = view.GetComponent<RectTransform>();

        if (!baseAnchoredPos.ContainsKey(view)) baseAnchoredPos[view] = rt.anchoredPosition;
        if (!baseScale.ContainsKey(view)) baseScale[view] = rt.localScale;

        var basePos = baseAnchoredPos[view];
        var baseSc = baseScale[view];

        rt.anchoredPosition = basePos + new Vector2(0f, 40f);
        rt.localScale = baseSc * 1.08f;

        view.SetSelectedVisual(true);
    }

    private void Deselect(CardView view)
    {
        var rt = view.GetComponent<RectTransform>();

        if (baseAnchoredPos.TryGetValue(view, out var pos))
            rt.anchoredPosition = pos;

        if (baseScale.TryGetValue(view, out var sc))
            rt.localScale = sc;

        view.SetSelectedVisual(false);
    }

    private IEnumerator FlyToCenter(CardView view, bool faceDownWhenLanded)
    {
        var rt = view.GetComponent<RectTransform>();
        var startPos = rt.position;
        var startRot = rt.rotation;
        var startScale = rt.localScale;

        var canvas = GetComponentInParent<Canvas>();
        if (canvas == null) canvas = FindFirstObjectByType<Canvas>();
        rt.SetParent(canvas.transform, worldPositionStays: true);

        int futureCount = pileViews.Count + 1;
        float tighten = Mathf.Pow(pileTightenFactor, Mathf.Max(0, futureCount - 1));

        float ox = Random.Range(-pileScatterX, pileScatterX) * tighten;
        float oy = Random.Range(-pileScatterY, pileScatterY) * tighten;

        Vector3 targetPos = centerPile.position + new Vector3(ox, oy, 0f);
        Quaternion targetRot = Quaternion.Euler(0, 0, Random.Range(-pileRotMax, pileRotMax));

        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime / flyDuration;
            float eased = 1f - Mathf.Pow(1f - t, 3f);

            rt.position = Vector3.Lerp(startPos, targetPos, eased);
            rt.rotation = Quaternion.Slerp(startRot, targetRot, eased);
            Vector3 targetScale = Vector3.one * pileCardScale;
            rt.localScale = Vector3.Lerp(startScale, targetScale, eased);

            yield return null;
        }

        rt.localScale = Vector3.one * pileCardScale;
        rt.SetParent(centerPile, worldPositionStays: true);
        rt.SetAsLastSibling();

        pileViews.Add(view);

        if (pileViews.Count > maxVisiblePileCards)
        {
            var oldest = pileViews[0];
            pileViews.RemoveAt(0);

            if (oldest != null)
                Destroy(oldest.gameObject);
        }

        RestackPileVisual();

        view.SetFaceDown(faceDownWhenLanded);
    }

    private void RestackPileVisual()
    {
        for (int i = 0; i < pileViews.Count; i++)
        {
            var v = pileViews[i];
            if (v == null) continue;

            var rt = v.GetComponent<RectTransform>();

            float t = (pileViews.Count <= 1) ? 0f : (float)i / (pileViews.Count - 1);
            float tighten = Mathf.Lerp(0.35f, 1f, t);

            float ox = Random.Range(-pileScatterX, pileScatterX) * tighten * 0.5f;
            float oy = Random.Range(-pileScatterY, pileScatterY) * tighten * 0.5f;

            rt.position = centerPile.position + new Vector3(ox, oy, 0f);
            rt.rotation = Quaternion.Euler(0, 0, Random.Range(-pileRotMax, pileRotMax));
            rt.SetAsLastSibling();
        }
    }

    private void OnPlayPressed()
    {
        // Player hem PlayerSelecting hem AwaitingPlayerLiarDecision'da kart oynayabilir
        if (state != GameFlowState.PlayerSelecting && state != GameFlowState.AwaitingPlayerLiarDecision) return;
        if (selectedViews.Count == 0) return;

        var played = selectedViews.Select(v => v.Data).ToList();
        StartCoroutine(PlayCardsRoutine(played));
    }

    private IEnumerator PlayCardsRoutine(List<CardDefinition> playedCards)
    {
        SetState(GameFlowState.PlayerAnimatingPlay);

        var viewsToPlay = selectedViews.ToList();

        lastPlayedViews.Clear();
        lastPlayedViews.AddRange(viewsToPlay);

        lastPlayedCards = viewsToPlay.ConvertAll(v => v.Data);
        lastPlayWasByPlayer = true;
        lastClaim = new PlayClaim { count = lastPlayedCards.Count, table = currentTableType };
        statusText.text = $"You claimed: {lastClaim.count} {currentTableType.ToString().ToUpper()}";

        for (int i = 0; i < viewsToPlay.Count; i++)
            Deselect(viewsToPlay[i]);

        for (int i = 0; i < viewsToPlay.Count; i++)
        {
            yield return FlyToCenter(viewsToPlay[i], faceDownWhenLanded: false);
            playerHandUI.Unregister(viewsToPlay[i]);
            yield return new WaitForSeconds(0.03f);
        }

        foreach (var c in playedCards)
        {
            playerHand.Remove(c);
        }

        selectedViews.Clear();

        playerHandUI.ShowCards(playerHand, faceDown: false);
        StartCoroutine(CacheBaseTransformsNextFrame());

        // Iki tarafin da eli bossa yeni round
        if (playerHand.Count == 0 && opponentHand.Count == 0)
        {
            statusText.text = "Both hands empty. New round.";
            yield return new WaitForSeconds(0.5f);
            StartNewRound();
            yield break;
        }

        // El bitince otomatik LIAR kontrolu
        if (TryGetForcedLiarCaller(out bool callerIsPlayer))
        {
            yield return ForcedLiarRoutine(callerIsPlayer);
            yield break;
        }

        SetState(GameFlowState.BotThinking);
        yield return new WaitForSeconds(0.2f);
        yield return BotDecisionAfterPlayerPlay();
    }

    private IEnumerator BotDecisionAfterPlayerPlay()
    {
        yield return new WaitForSeconds(0.35f);

        int totalMatchable = tableCardCopies + jokerCopies;

        string requiredId = currentTableType == TableType.Ace ? "ace" :
                            currentTableType == TableType.King ? "king" : "queen";

        int botMatchableInHand = 0;
        for (int i = 0; i < opponentHand.Count; i++)
        {
            if (opponentHand[i].id == requiredId || opponentHand[i].id == "joker")
                botMatchableInHand++;
        }

        int maxPlayerCouldHave = totalMatchable - botMatchableInHand;

        bool definitelyLiar = lastClaim.count > maxPlayerCouldHave;

        float sizeBoost = 0.10f * (lastClaim.count - 1);
        float chance = botLiarBaseChance + sizeBoost;

        bool botCallsLiar = definitelyLiar || (Random.value < chance);

        if (botCallsLiar)
        {
            statusText.text = "Opponent: LIAR!";
            yield return new WaitForSeconds(0.3f);
            SetState(GameFlowState.ResolvingLiar);
            yield return RevealThenResolve(callerIsPlayer: false);
            yield break;
        }

        yield return OpponentPlaysSmart();
    }

    private IEnumerator OpponentPlaysSmart()
    {
        SetState(GameFlowState.BotAnimatingPlay);

        if (opponentHand.Count == 0) yield break;

        int max = Mathf.Min(3, opponentHand.Count);
        int playCount = Random.Range(1, max + 1);

        bool wantBluff = Random.value < botBluffChance;

        string requiredId = currentTableType == TableType.Ace ? "ace" :
                            currentTableType == TableType.King ? "king" : "queen";

        var views = opponentHandUI.GetSpawnedViews();

        List<CardView> chosen = new List<CardView>(playCount);

        if (!wantBluff)
        {
            for (int i = 0; i < views.Count && chosen.Count < playCount; i++)
            {
                var d = views[i].Data;
                if (d.id == requiredId || d.id == "joker")
                    chosen.Add(views[i]);
            }

            if (chosen.Count < playCount)
                wantBluff = true;
        }

        if (wantBluff)
        {
            chosen.Clear();

            CardView bad = null;
            for (int i = 0; i < views.Count; i++)
            {
                var d = views[i].Data;
                bool matchable = (d.id == requiredId || d.id == "joker");
                if (!matchable)
                {
                    bad = views[i];
                    break;
                }
            }

            if (bad != null)
                chosen.Add(bad);

            while (chosen.Count < playCount && views.Count > chosen.Count)
            {
                var v = views[Random.Range(0, views.Count)];
                if (!chosen.Contains(v))
                    chosen.Add(v);
            }
        }

        if (chosen.Count == 0) yield break;

        lastPlayedCards = new List<CardDefinition>();
        for (int i = 0; i < chosen.Count; i++)
            lastPlayedCards.Add(chosen[i].Data);

        lastPlayWasByPlayer = false;
        lastClaim = new PlayClaim { count = chosen.Count, table = currentTableType };

        statusText.text = $"Opponent claimed: {lastClaim.count} {currentTableType.ToString().ToUpper()}";

        // lastPlayedViews'i chosen dolduktan sonra kaydet
        lastPlayedViews.Clear();
        lastPlayedViews.AddRange(chosen);

        for (int i = 0; i < chosen.Count; i++)
        {
            yield return FlyToCenter(chosen[i], faceDownWhenLanded: true);
            opponentHandUI.Unregister(chosen[i]);
            opponentHand.Remove(chosen[i].Data);
            yield return new WaitForSeconds(0.05f);
        }

        if (opponentHandUI.ContainerRect != null)
            LayoutRebuilder.ForceRebuildLayoutImmediate(opponentHandUI.ContainerRect);

        // Iki tarafin da eli bossa yeni round
        if (playerHand.Count == 0 && opponentHand.Count == 0)
        {
            statusText.text = "Both hands empty. New round.";
            yield return new WaitForSeconds(0.5f);
            StartNewRound();
            yield break;
        }

        // El bitince otomatik LIAR kontrolu
        if (TryGetForcedLiarCaller(out bool callerIsPlayer))
        {
            yield return ForcedLiarRoutine(callerIsPlayer);
            yield break;
        }

        SetState(GameFlowState.AwaitingPlayerLiarDecision);
        statusText.text += "\nYour turn. Press LIAR or play cards.";
    }

    private void OnMenuPressed()
    {
        bool busy = (state == GameFlowState.Dealing ||
                     state == GameFlowState.PlayerAnimatingPlay ||
                     state == GameFlowState.BotThinking ||
                     state == GameFlowState.BotAnimatingPlay ||
                     state == GameFlowState.ResolvingLiar);
        if (busy) return;
        SceneLoader.LoadMainMenu();
    }

    private void OnRestartGamePressed()
    {
        bool busy = (state == GameFlowState.Dealing ||
                     state == GameFlowState.PlayerAnimatingPlay ||
                     state == GameFlowState.BotThinking ||
                     state == GameFlowState.BotAnimatingPlay ||
                     state == GameFlowState.ResolvingLiar);
        if (busy) return;
        RestartGame();
    }


    private IEnumerator DealHandsAnimated(List<CardDefinition> playerCards, List<CardDefinition> oppCards)
    {
        opponentHandUI.Clear();
        playerHandUI.Clear();

        int total = Mathf.Max(playerCards.Count, oppCards.Count);

        for (int i = 0; i < total; i++)
        {
            if (i < playerCards.Count)
                yield return DealOneCardToHand(playerHandUI, playerCards[i], faceDown: false, clickable: true);

            if (i < oppCards.Count)
                yield return DealOneCardToHand(opponentHandUI, oppCards[i], faceDown: true, clickable: false);
        }

        StartCoroutine(CacheBaseTransformsNextFrame());
    }

    private IEnumerator DealOneCardToHand(HandUI handUI, CardDefinition data, bool faceDown, bool clickable)
    {
        var view = handUI.SpawnCard(data, faceDown, clickable);
        var rt = view.GetComponent<RectTransform>();

        if (handUI.ContainerRect != null)
            LayoutRebuilder.ForceRebuildLayoutImmediate(handUI.ContainerRect);

        Vector3 targetWorldPos = rt.position;

        Transform flyParent = deckSpawnPoint.parent;
        rt.SetParent(flyParent, worldPositionStays: true);
        rt.position = deckSpawnPoint.position;

        float t = 0f;
        Vector3 start = rt.position;

        while (t < 1f)
        {
            t += Time.deltaTime / dealFlyDuration;
            float eased = 1f - Mathf.Pow(1f - t, 3f);
            rt.position = Vector3.Lerp(start, targetWorldPos, eased);
            yield return null;
        }

        rt.SetParent(handUI.Container, worldPositionStays: true);

        if (handUI.ContainerRect != null)
            LayoutRebuilder.ForceRebuildLayoutImmediate(handUI.ContainerRect);
    }

    private void PickNewTableType()
    {
        int r = Random.Range(0, 3);
        currentTableType = (TableType)r;

        if (tableTypeText != null)
            tableTypeText.text = $"TABLE: {currentTableType.ToString().ToUpper()}";
    }

    private void OnLiarPressed()
    {
        // Player hem PlayerSelecting hem AwaitingPlayerLiarDecision'da LIAR basabilir
        if (state != GameFlowState.PlayerSelecting && state != GameFlowState.AwaitingPlayerLiarDecision) return;
        // Son hamle rakibe ait olmalidir
        if (lastPlayedCards == null || lastPlayedCards.Count == 0 || lastPlayWasByPlayer) return;
        SetState(GameFlowState.ResolvingLiar);
        StartCoroutine(RevealThenResolve(callerIsPlayer: true));
    }

    private bool TryGetForcedLiarCaller(out bool callerIsPlayer)
    {
        bool playerHas = playerHand.Count > 0;
        bool oppHas = opponentHand.Count > 0;

        callerIsPlayer = playerHas; // sadece 1 taraf kart tasiyorsa, kart tasiyan taraf LIAR'a zorlanir

        // Ikisi de kart tasiyorsa => zorunlu liar yok
        if (playerHas && oppHas) return false;

        // Ikisi de bossa => zorunlu liar yok (round direkt yenilenebilir)
        if (!playerHas && !oppHas) return false;

        // Sadece biri kart tasiyorsa => zorunlu liar var
        return true;
    }

    private IEnumerator ForcedLiarRoutine(bool callerIsPlayer)
    {
        SetState(GameFlowState.ResolvingLiar);

        statusText.text = callerIsPlayer
            ? "Opponent has no cards. Forced LIAR!"
            : "You have no cards. Opponent forced LIAR!";

        yield return new WaitForSeconds(0.5f);
        yield return RevealThenResolve(callerIsPlayer);
    }

    private IEnumerator RevealThenResolve(bool callerIsPlayer)
    {
        if (gameOver) yield break;
        if (lastPlayedViews.Count == 0)
        {
            // View yoksa direkt resolve
            ResolveLiarCall(callerIsPlayer);
            yield break;
        }

        // Hangi tip isteniyor?
        string requiredId = currentTableType == TableType.Ace ? "ace" :
                            currentTableType == TableType.King ? "king" : "queen";

        // Overlay ac
        if (revealOverlay != null) revealOverlay.SetActive(true);

        // Kartlari one al, hedef pozisyonlari hesapla (ortalanmis sira)
        int n = lastPlayedViews.Count;
        float startX = -(n - 1) * 0.5f * revealSpacing;

        // Kartlarin eski parent/transform bilgilerini sakla
        var oldParents = new Transform[n];
        var oldWorldPos = new Vector3[n];
        var oldRot = new Quaternion[n];
        var oldScale = new Vector3[n];

        for (int i = 0; i < n; i++)
        {
            var v = lastPlayedViews[i];
            if (v == null) continue;

            var rt = v.GetComponent<RectTransform>();

            oldParents[i] = rt.parent;
            oldWorldPos[i] = rt.position;
            oldRot[i] = rt.rotation;
            oldScale[i] = rt.localScale;

            // Karti ac (rakibinki kapaliysa gormek istiyoruz)
            v.SetFaceDown(false);

            // Renk: uyuyorsa yesil, uymuyorsa kirmizi (Joker wild)
            bool match = (v.Data.id == "joker" || v.Data.id == requiredId);
            v.SetResultTint(match ? new Color(0.55f, 0.95f, 0.55f, 1f)
                                  : new Color(1f, 0.55f, 0.55f, 1f));

            // RevealAnchor altina al, ustte cizilsin
            if (revealAnchor != null)
            {
                rt.SetParent(revealAnchor, worldPositionStays: true);
                rt.SetAsLastSibling();
            }
        }

        // Animasyon: kartlari RevealAnchor'da hizali hedeflere tasi + buyut
        if (revealAnchor != null)
        {
            float t = 0f;
            while (t < 1f)
            {
                t += Time.deltaTime / revealAnimDuration;
                float eased = 1f - Mathf.Pow(1f - t, 3f);

                for (int i = 0; i < n; i++)
                {
                    var v = lastPlayedViews[i];
                    if (v == null) continue;

                    var rt = v.GetComponent<RectTransform>();

                    Vector3 targetWorld = revealAnchor.TransformPoint(new Vector3(startX + i * revealSpacing, 0f, 0f));
                    rt.position = Vector3.Lerp(oldWorldPos[i], targetWorld, eased);
                    rt.rotation = Quaternion.Slerp(oldRot[i], Quaternion.identity, eased);
                    rt.localScale = Vector3.Lerp(oldScale[i], Vector3.one * revealScale, eased);
                }
                yield return null;
            }
        }

        // Biraz ekranda tut
        yield return new WaitForSeconds(revealHoldTime);

        // Overlay kapatmadan once kartlari eski yerine geri koy
        for (int i = 0; i < n; i++)
        {
            var v = lastPlayedViews[i];
            if (v == null) continue;

            var rt = v.GetComponent<RectTransform>();

            if (oldParents[i] != null)
            {
                rt.SetParent(oldParents[i], worldPositionStays: true);
                rt.position = oldWorldPos[i];
                rt.rotation = oldRot[i];
                rt.localScale = oldScale[i];
            }

            v.ResetTint();
            // Rakip kartlarinin pile'da kapali kalmasini istiyorsan:
            if (!lastPlayWasByPlayer) v.SetFaceDown(true);
        }

        if (revealOverlay != null) revealOverlay.SetActive(false);

        // Simdi gercek ceza cozumu
        ResolveLiarCall(callerIsPlayer);
    }

    private void ResolveLiarCall(bool callerIsPlayer)
    {
        if (gameOver) return;
        if (lastPlayedCards == null || lastPlayedCards.Count == 0) return;

        bool isTruth = AreCardsMatchingTable(lastPlayedCards, currentTableType);

        string message = "";

        if (!isTruth)
        {
            if (lastPlayWasByPlayer)
            {
                playerLives--;
                message = callerIsPlayer
                    ? $"LIAR CORRECT! You lied. -1 life ({playerLives}/{maxLives})"
                    : $"OPPONENT CALLED LIAR! You lied. -1 life ({playerLives}/{maxLives})";
            }
            else
            {
                opponentLives--;
                message = callerIsPlayer
                    ? $"LIAR CORRECT! Opponent lied. Opponent -1 life ({opponentLives}/{maxLives})"
                    : $"OPPONENT CALLED LIAR WRONG TARGET. Opponent -1 life ({opponentLives}/{maxLives})";
            }
        }
        else
        {
            if (callerIsPlayer)
            {
                playerLives--;
                message = $"LIAR WRONG! You lose 1 life. ({playerLives}/{maxLives})";
            }
            else
            {
                opponentLives--;
                message = $"OPPONENT LIAR WRONG! Opponent loses 1 life. ({opponentLives}/{maxLives})";
            }
        }

        statusText.text = message;
        RefreshLivesUI();

        if (playerLives <= 0 || opponentLives <= 0)
        {
            SetState(GameFlowState.GameOver);
            ShowGameOver(playerLives > 0);
            return;
        }

        SetState(GameFlowState.RoundEnd);
        StartCoroutine(ShowResultThenRestart(message));
    }

    private IEnumerator ShowResultThenRestart(string message)
    {
        if (resultPopup != null)
            yield return resultPopup.Show(message);
        else
            yield return new WaitForSeconds(0.8f);

        StartNewRound();
    }

    private void ShowGameOver(bool playerWon)
    {
        gameOver = true;
        gameOverPanel.SetActive(true);
        gameOverText.text = playerWon ? "YOU WIN!" : "YOU LOSE!";
    }

    private bool AreCardsMatchingTable(List<CardDefinition> cards, TableType tableType)
    {
        string requiredId = tableType == TableType.Ace ? "ace" :
                            tableType == TableType.King ? "king" : "queen";

        for (int i = 0; i < cards.Count; i++)
        {
            if (cards[i] == null) return false;

            // Joker wild: her masaya uyar
            if (cards[i].id == "joker")
                continue;

            if (cards[i].id != requiredId)
                return false;
        }
        return true;
    }
}
