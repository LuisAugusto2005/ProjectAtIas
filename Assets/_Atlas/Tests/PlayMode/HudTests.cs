using System.Collections;
using Atlas.Core;
using Atlas.UI;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

/// <summary>
/// As três HUDs na cena de verdade: nenhuma escala, nenhuma tem borda, e a de memória só aparece
/// no instante em que se ganha uma.
/// <para>
/// Carrega a cena em vez de montar um <see cref="LevelSession"/> sintético de propósito: metade do
/// que pode dar errado aqui está nos campos serializados do <c>Level Session</c>, não no código.
/// Um campo novo num componente já gravado carrega 0, e com 0 os fades dividem por zero — era
/// exatamente o estado em que esta mudança nasceu.
/// </para>
/// </summary>
public sealed class HudTests
{
    private const string Scene = "Assets/_Atlas/CulturalScenes/Mesopotamia.unity";

    private LevelSession session;
    private QuestTrackerUI tracker;
    private MemoryToast toast;
    private CarriedItemHud carried;

    [UnitySetUp]
    public IEnumerator SetUp()
    {
        yield return SceneManager.LoadSceneAsync(Scene);
        yield return null; // Start() das HUDs monta os canvas

        session = LevelSession.Current;
        tracker = Object.FindFirstObjectByType<QuestTrackerUI>();
        toast = Object.FindFirstObjectByType<MemoryToast>();
        carried = Object.FindFirstObjectByType<CarriedItemHud>();
        Assert.NotNull(session, "Sem Level Session não há HUD nenhuma.");
        Assert.NotNull(tracker);
        Assert.NotNull(toast);
        Assert.NotNull(carried);
    }

    // ---- a armadilha do campo serializado -----------------------------------

    [UnityTest]
    public IEnumerator EveryTimingSurvivesAComponentSavedBeforeTheFieldExisted()
    {
        // Os tempos chegam da cena; se um vier 0, o fade divide por zero e vira NaN.
        Assert.Greater(tracker.flashSeconds, 0f, "QuestTrackerUI.flashSeconds");
        Assert.Greater(tracker.scanlineSpeed, 0f, "QuestTrackerUI.scanlineSpeed");
        Assert.Greater(toast.fadeInSeconds, 0f, "MemoryToast.fadeInSeconds");
        Assert.Greater(toast.holdSeconds, 0f, "MemoryToast.holdSeconds");
        Assert.Greater(toast.fadeOutSeconds, 0f, "MemoryToast.fadeOutSeconds");
        Assert.Greater(carried.enterSeconds, 0f, "CarriedItemHud.enterSeconds");
        Assert.AreNotEqual(0f, carried.enterSlide, "CarriedItemHud.enterSlide");

        var group = Canvas(tracker, "Quest Tracker").GetComponent<CanvasGroup>();
        for (int i = 0; i < 5; i++) yield return null;
        Assert.IsFalse(float.IsNaN(group.alpha), "O alfa do tracker virou NaN.");
        Assert.AreEqual(1f, group.alpha, 0.001f, "Em repouso o tracker fica cheio.");
    }

    // ---- sem moldura --------------------------------------------------------

    [UnityTest]
    public IEnumerator TheTrackerIsAProjection_NotAFramedWindow()
    {
        var holo = Canvas(tracker, "Quest Tracker").transform.Find("Panel/Holo");
        Assert.NotNull(holo, "O tracker não está montado em HoloStyle.Holo.");
        Assert.NotNull(holo.Find("Wash"), "Falta a lavagem de vidro.");
        Assert.NotNull(holo.Find("Tick"), "Falta o traço de destaque.");
        Assert.NotNull(holo.Find("Scanlines"));
        Assert.IsNull(holo.Find("Edge"), "Holo não desenha borda: 'Edge' é de Panel.");

        // E as scanlines andam, em vez de ficarem congeladas como antes.
        var scanlines = holo.Find("Scanlines").GetComponent<RawImage>();
        float before = scanlines.uvRect.y;
        for (int i = 0; i < 10; i++) yield return null;
        Assert.AreNotEqual(before, scanlines.uvRect.y, "As scanlines deveriam rolar devagar.");
        Assert.Less(scanlines.color.a, 0.25f, "Num painel permanente elas ficam quase invisíveis.");
    }

    [UnityTest]
    public IEnumerator TheGhostCarriesTheTextWithoutColourTags()
    {
        var canvas = Canvas(tracker, "Quest Tracker");
        var panel = canvas.transform.Find("Panel");
        var ghost = panel.Find("Ghost").GetComponent<TextMeshProUGUI>();
        var label = panel.Find("Label").GetComponent<TextMeshProUGUI>();

        // Recém-carregada a cena, só 'start' foi alcançado e nenhuma linha está liberada, então o
        // tracker está escondido e não tem texto. Abrir o hub é o que dá a ele algo a dizer.
        Assert.IsFalse(canvas.gameObject.activeSelf, "Sem subquest ativa, o tracker não aparece.");
        session.State.Reach(session.Definition.FindNode("hub"));
        yield return null;

        Assert.IsTrue(canvas.gameObject.activeSelf, "Com o hub aberto, a linha A entra no tracker.");
        StringAssert.Contains("Caminho da escrita", label.text);
        Assert.IsNotEmpty(ghost.text, "O fantasma recebe o texto junto com o rótulo.");
        StringAssert.Contains("Caminho da escrita", ghost.text, "E o mesmo texto.");
        // Uma tag de cor sobrescreveria a cor do vértice e o fantasma apareceria opaco, por cima.
        StringAssert.DoesNotContain("<color", ghost.text);
        Assert.Less(ghost.color.a, 0.5f);
    }

    [UnityTest]
    public IEnumerator ChangingObjective_RampsUpOnce_WithoutStrobing()
    {
        var canvas = Canvas(tracker, "Quest Tracker");
        var group = canvas.GetComponent<CanvasGroup>();
        tracker.flashSeconds = 1.5f; // alongado, para a rampa não caber num quadro

        session.State.Reach(session.Definition.FindNode("hub"));
        yield return null;
        Assert.Less(group.alpha, 1f, "A mudança entra escura e sobe.");

        // Monotônica: um estrobo (Abs(Sin)) desceria em algum momento do caminho.
        float previous = group.alpha;
        float deadline = Time.realtimeSinceStartup + tracker.flashSeconds + 0.5f;
        while (Time.realtimeSinceStartup < deadline)
        {
            Assert.GreaterOrEqual(group.alpha, previous - 0.001f,
                "O alfa só sobe: pulsar lê como interface quebrada.");
            previous = group.alpha;
            yield return null;
        }
        Assert.AreEqual(1f, group.alpha, 0.001f, "E para no cheio.");
    }

    // ---- nada escala --------------------------------------------------------

    [UnityTest]
    public IEnumerator TakingAnItem_SlidesTheSlotIn_WithoutScalingIt()
    {
        var panel = Canvas(carried, "Carried Item HUD").transform.Find("Carried") as RectTransform;
        Assert.IsFalse(panel.gameObject.activeSelf, "Mão vazia, vaga escondida.");
        // Escondida, a vaga está em repouso: é daqui que ela desliza.
        float home = panel.anchoredPosition.x;
        carried.enterSeconds = 1.5f; // alongado, para a entrada não caber num quadro lento

        Assert.IsTrue(session.State.GrantItem("item.stylus"), "O estilete é material de missão.");
        yield return null;
        Assert.IsTrue(panel.gameObject.activeSelf, "A vaga aparece ao receber.");

        float maxScale = 0f, maxX = float.MinValue, minAlpha = 1f;
        var group = panel.GetComponent<CanvasGroup>();
        float deadline = Time.realtimeSinceStartup + carried.enterSeconds + 0.5f;
        while (Time.realtimeSinceStartup < deadline)
        {
            maxScale = Mathf.Max(maxScale, panel.localScale.x);
            maxX = Mathf.Max(maxX, panel.anchoredPosition.x);
            minAlpha = Mathf.Min(minAlpha, group.alpha);
            yield return null;
        }
        Assert.AreEqual(1f, maxScale, 0.0001f, "Nenhum painel escala: isso lê como UI quebrada.");
        Assert.Greater(maxX, home, "A vaga entra deslocada para a direita.");
        Assert.AreEqual(home, panel.anchoredPosition.x, 0.01f, "E assenta no lugar.");
        Assert.Less(minAlpha, 1f, "A entrada tem fade.");
        Assert.AreEqual(1f, group.alpha, 0.001f, "Que termina cheio.");

        var name = Canvas(carried, "Carried Item HUD").transform.Find("Carried/Caption/Label")
            .GetComponent<TextMeshProUGUI>();
        StringAssert.Contains("Estilete de junco", name.text);
    }

    [UnityTest]
    public IEnumerator FinishingTheMission_HidesTheSlotAgain()
    {
        var panel = Canvas(carried, "Carried Item HUD").transform.Find("Carried");
        session.State.GrantItem("item.stylus");
        yield return null;
        Assert.IsTrue(panel.gameObject.activeSelf);

        Assert.IsTrue(session.State.RemoveItem("item.stylus"));
        yield return null;
        Assert.IsFalse(panel.gameObject.activeSelf, "A vaga some ao entregar, e esse sumir é o aviso.");
    }

    // ---- a memória avisa e vai embora ---------------------------------------

    [UnityTest]
    public IEnumerator AMemoryAnnouncesItselfOnce_AndThenGoesAway()
    {
        var root = Canvas(toast, "Memory Toast").transform.Find("Toast");
        Assert.IsFalse(root.gameObject.activeSelf, "Nada no centro da tela antes de ganhar uma memória.");

        session.State.GrantItem("fragment_a");
        yield return null;
        Assert.IsTrue(root.gameObject.activeSelf, "Fechar uma linha anuncia a memória.");

        var name = root.Find("Caption/Label").GetComponent<TextMeshProUGUI>();
        StringAssert.Contains("Memória da escrita", name.text);

        var group = root.GetComponent<CanvasGroup>();
        float peak = 0f;
        float deadline = Time.realtimeSinceStartup + toast.fadeInSeconds + toast.holdSeconds
                         + toast.fadeOutSeconds + 1f;
        while (root.gameObject.activeSelf && Time.realtimeSinceStartup < deadline)
        {
            peak = Mathf.Max(peak, group.alpha);
            Assert.AreEqual(1f, root.localScale.x, 0.0001f, "O aviso faz fade, não pulsa.");
            yield return null;
        }
        Assert.AreEqual(1f, peak, 0.01f, "O aviso chega a ficar cheio antes de sumir.");
        Assert.IsFalse(root.gameObject.activeSelf, "E depois sai da tela sozinho.");
    }

    [UnityTest]
    public IEnumerator TwoGrantsInOneNode_Queue_InsteadOfOverwriting()
    {
        var root = Canvas(toast, "Memory Toast").transform.Find("Toast");
        var name = root.Find("Caption/Label").GetComponent<TextMeshProUGUI>();

        // Um nó pode conceder duas memórias; a segunda não pode engolir a primeira.
        session.State.GrantItem("fragment_a");
        session.State.GrantItem("fragment_b");
        yield return null;
        StringAssert.Contains("Memória da escrita", name.text, "A primeira é a que aparece primeiro.");

        float deadline = Time.realtimeSinceStartup + toast.fadeInSeconds + toast.holdSeconds
                         + toast.fadeOutSeconds + 2f;
        while (!name.text.Contains("cevada") && Time.realtimeSinceStartup < deadline) yield return null;
        StringAssert.Contains("Memória da cevada", name.text, "A segunda entra depois que a primeira sai.");
    }

    [UnityTest]
    public IEnumerator AConsumableDoesNotAnnounceItself()
    {
        var root = Canvas(toast, "Memory Toast").transform.Find("Toast");

        session.State.GrantItem("item.cylinder_seal");
        yield return null;
        yield return null;

        Assert.IsFalse(root.gameObject.activeSelf,
            "Só memória avisa; consumível é coisa de inventário, aparece no menu de pausa.");
    }

    /// <summary>O canvas que a HUD monta como filho do objeto da sessão.</summary>
    private static Canvas Canvas(Component hud, string name)
    {
        var child = hud.transform.Find(name);
        Assert.NotNull(child, $"A HUD não montou o canvas '{name}'.");
        return child.GetComponent<Canvas>();
    }
}
