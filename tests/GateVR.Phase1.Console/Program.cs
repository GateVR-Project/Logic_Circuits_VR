using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using GateVR.Application;
using GateVR.Domain.Entities;
using GateVR.Infrastructure;
using GateVR.Domain.Interfaces;

internal static class Phase1LogicTests
{
    private static int _failures;

    public static int Main()
    {
        Console.WriteLine("Fase 1 — motor lógico sin UnityEngine");
        TestAndPropagation();
        TestOrPropagation();
        TestNotAndCascade();
        TestGateUsesEvaluate();
        TestConnectionRules();
        TestCycleRejectionKeepsPreviousCable();
        TestExerciseValidation();
        TestWrongGateKeepsTheExercise();
        TestAdvanceConfiguresTheStationGate();
        TestLessonProgress();
        TestNotExercise();
        TestReplacingGateDropsOldSubscriptions();
        TestDirectSwitchIsRejectedWithoutMutating();
        TestResetCircuit();
        TestSevenGateTables();
        TestGateSubstitutionKeepsCompatibleInputs();
        TestCompoundNetworks();
        TestDiagnosis();
        TestStationLayout();
        TestSessionPersistence();
        TestSharedSignal();
        TestInventoryEvents();
        TestOrientationMetrics();

        if (_failures == 0)
        {
            Console.WriteLine("RESULTADO: todas las pruebas pasaron.");
            return 0;
        }

        Console.WriteLine("RESULTADO: " + _failures + " prueba(s) fallaron.");
        return 1;
    }

    private static void TestAndPropagation()
    {
        Section("AND Switch -> Gate -> LED");
        SwitchNode a = new SwitchNode();
        SwitchNode b = new SwitchNode();
        GateNode gate = new GateNode(new AndGate());
        LedNode led = new LedNode();
        bool lastLit = true;
        int changes = 0;
        led.OnLitStateChanged += lit =>
        {
            lastLit = lit;
            changes++;
        };

        Check(gate.RequiredInputCount == 2, "AND pide 2 entradas");
        Check(gate.TryConnectInputA(a).IsValid, "conecta A");
        Check(led.TryConnect(gate).IsValid, "LED escucha la compuerta antes de cerrar el circuito");
        Check(!led.IsLit, "con una sola entrada el LED sigue apagado");

        Check(gate.TryConnectInputB(b).IsValid, "conecta B");
        Check(!gate.GetSignal() && !led.IsLit, "00 -> 0");

        a.SetState(true);
        Check(!gate.GetSignal() && !led.IsLit && !lastLit, "10 -> 0");
        b.SetState(true);
        Check(gate.GetSignal() && led.IsLit && lastLit, "11 -> 1");
        a.Toggle();
        Check(!a.IsOn && !led.IsLit, "01 -> 0");
        Check(changes >= 2, "el LED notificó el encendido y el apagado");
    }

    private static void TestOrPropagation()
    {
        Section("OR Switch -> Gate -> LED");
        SwitchNode a = new SwitchNode();
        SwitchNode b = new SwitchNode();
        GateNode gate = new GateNode(new OrGate());
        LedNode led = new LedNode();
        Check(ConnectBinary(gate, a, b, led), "cableado OR");

        Check(!led.IsLit, "00 -> 0");
        b.SetState(true);
        Check(led.IsLit && gate.GetSignal(), "01 -> 1");
        b.SetState(false);
        a.SetState(true);
        Check(led.IsLit, "10 -> 1");
        b.SetState(true);
        Check(led.IsLit, "11 -> 1");
    }

    private static void TestNotAndCascade()
    {
        Section("Cascada Switch -> NOT -> AND -> LED");
        SwitchNode a = new SwitchNode();
        SwitchNode b = new SwitchNode();
        GateNode not = new GateNode(new NotGate());
        GateNode and = new GateNode(new AndGate());
        LedNode led = new LedNode();

        var rejected = not.TryConnectInputB(a);
        Check(!rejected.IsValid && not.InputB == null, "NOT rechaza la entrada B: " + rejected.ErrorMessage);
        Check(not.RequiredInputCount == 1, "NOT pide 1 entrada");
        Check(not.TryConnectInputA(a).IsValid, "NOT entrada A");
        Check(and.TryConnectInputA(not).IsValid, "AND recibe NOT");
        Check(and.TryConnectInputB(b).IsValid, "AND recibe B");
        Check(led.TryConnect(and).IsValid, "LED recibe AND");

        Check(not.GetSignal() && !led.IsLit, "A=0 invierte a 1 y AND queda en 0");
        b.SetState(true);
        Check(led.IsLit && and.GetSignal(), "A=0 B=1 -> NOT=1 AND=1");
        a.SetState(true);
        Check(!not.GetSignal() && !led.IsLit, "A=1 B=1 -> NOT=0 AND=0");

        GateNode namedNot = new GateNode(new NameOnlyNotGate());
        Check(namedNot.RequiredInputCount == 1, "una compuerta llamada NOT también pide 1 entrada");
    }

    private static void TestGateUsesEvaluate()
    {
        Section("GateNode delega en ILogicGate.Evaluate");
        ProbeGate probe = new ProbeGate();
        GateNode gate = new GateNode(probe);
        SwitchNode a = new SwitchNode();
        SwitchNode b = new SwitchNode();
        a.SetState(true);
        b.SetState(true);

        gate.TryConnectInputA(a);
        Check(probe.Calls == 0, "con una entrada faltante no evalúa la compuerta");
        gate.TryConnectInputB(b);
        Check(probe.Calls == 1, "al completar las entradas llama a Evaluate");
        Check(gate.GetSignal(), "la salida queda en 1");
        int callsBeforeToggle = probe.Calls;
        a.SetState(false);
        Check(probe.Calls == callsBeforeToggle + 1, "un cambio de entrada vuelve a evaluar");
        Check(!gate.GetSignal(), "la salida pasa a 0");
    }

    private static void TestConnectionRules()
    {
        Section("Reglas de conexión y ciclos");
        SwitchNode a = new SwitchNode();
        SwitchNode b = new SwitchNode();
        GateNode gate = new GateNode(new AndGate());

        var first = gate.TryConnectInputA(a);
        var occupied = gate.TryConnectInputA(b);
        Check(first.IsValid, "primer cable aceptado");
        Check(!occupied.IsValid && ReferenceEquals(gate.InputA, a), "el segundo cable se rechaza: " + occupied.ErrorMessage);
        Check(SubscriberCount(a) == 1, "la fuente no queda suscrita dos veces");

        var replaced = gate.ReplaceInputA(b);
        Check(replaced.IsValid && ReferenceEquals(gate.InputA, b), "ReplaceInputA cambia el cable");
        Check(SubscriberCount(a) == 0 && SubscriberCount(b) == 1, "la fuente anterior queda desuscrita");

        var self = gate.TryConnectInputB(gate);
        Check(!self.IsValid && gate.InputB == null, "rechaza el lazo directo: " + self.ErrorMessage);

        GateNode downstream = new GateNode(new OrGate());
        Check(downstream.TryConnectInputA(gate).IsValid, "B puede escuchar a A");
        var back = gate.TryConnectInputB(downstream);
        Check(!back.IsValid && gate.InputB == null, "rechaza A <- B cuando B ya depende de A: " + back.ErrorMessage);

        GateNode third = new GateNode(new AndGate());
        Check(third.TryConnectInputA(downstream).IsValid, "C escucha a B");
        var longCycle = gate.ReplaceInputA(third);
        Check(!longCycle.IsValid && ReferenceEquals(gate.InputA, b), "rechaza el ciclo A-B-C y conserva el cable previo");

        GateNode sibling = new GateNode(new AndGate());
        Check(sibling.TryConnectInputA(a).IsValid, "otra compuerta puede compartir el interruptor");
        Check(gate.TryConnectInputB(sibling).IsValid, "no es ciclo si la fuente no depende de este nodo");

        LedNode led = new LedNode();
        Check(led.TryConnect(null).IsValid == false, "LED rechaza una fuente nula");
        Check(led.TryConnect(gate).IsValid, "LED acepta la compuerta");
        Check(!led.TryConnect(a).IsValid && ReferenceEquals(led.Input, gate), "LED rechaza un segundo cable");

        a.SetState(true);
        sibling.TryConnectInputB(b);
        b.SetState(true);
        Check(led.IsLit, "el reemplazo y el fan-out siguen propagando hasta el LED");
        led.Disconnect();
        bool litAfterDisconnect = led.IsLit;
        a.SetState(false);
        Check(!litAfterDisconnect && !led.IsLit && led.Input == null, "al desconectar, el LED deja de seguir la compuerta");
        Check(!gate.GetSignal(), "la compuerta sí vio el apagado del interruptor");
    }

    private static void TestCycleRejectionKeepsPreviousCable()
    {
        Section("Un ciclo rechazado no corta el cable que ya funcionaba");
        SwitchNode a = new SwitchNode();
        SwitchNode b = new SwitchNode();
        a.SetState(true);
        b.SetState(true);
        GateNode and = new GateNode(new AndGate());
        LedNode led = new LedNode();
        and.TryConnectInputA(a);
        and.TryConnectInputB(b);
        led.TryConnect(and);
        Check(led.IsLit, "AND encendido antes del intento de ciclo");

        GateNode not = new GateNode(new NotGate());
        not.TryConnectInputA(and);
        var rejected = and.ReplaceInputA(not);
        Check(!rejected.IsValid && ReferenceEquals(and.InputA, a), rejected.ErrorMessage);
        a.SetState(false);
        Check(!led.IsLit, "el interruptor original sigue gobernando el LED");
    }

    private static void TestExerciseValidation()
    {
        Section("Validación estructural y tabla de verdad");
        PracticeSessionService session = new PracticeSessionService();
        Check(session.Exercises.Count == 13, "hay siete fundamentos, tres prácticas compuestas y tres diagnósticos");
        Check(session.CurrentExercise.Id == "and-01", "el ejercicio inicial es AND");

        SwitchNode a = new SwitchNode();
        SwitchNode b = new SwitchNode();
        GateNode and = new GateNode(new AndGate());
        LedNode led = new LedNode();
        and.TryConnectInputA(a);
        and.TryConnectInputB(b);
        led.TryConnect(and);
        a.SetState(true);

        var success = session.ValidateCurrentCircuit(a, b, and, led);
        Check(success.IsSuccess, success.FeedbackMessage);
        Check(a.IsOn && !b.IsOn && !led.IsLit, "restaura A=1, B=0 y el LED de esa combinación");

        session.SelectExercise("or-01");
        var wrongExercise = session.ValidateCurrentCircuit(a, b, and, led);
        Check(!wrongExercise.IsSuccess && wrongExercise.FeedbackMessage.Contains("requiere una compuerta OR"), wrongExercise.FeedbackMessage);
        Check(a.IsOn && !b.IsOn, "el rechazo estructural no altera los interruptores");

        session.SelectExercise("AND-01");
        GateNode or = new GateNode(new OrGate());
        LedNode orLed = new LedNode();
        or.TryConnectInputA(a);
        or.TryConnectInputB(b);
        orLed.TryConnect(or);
        var wrongType = session.ValidateCurrentCircuit(a, b, or, orLed);
        Check(!wrongType.IsSuccess && wrongType.FeedbackMessage.Contains("requiere una compuerta AND"), wrongType.FeedbackMessage);

        GateNode partial = new GateNode(new AndGate());
        LedNode partialLed = new LedNode();
        partial.TryConnectInputA(a);
        partialLed.TryConnect(partial);
        var missing = session.ValidateCurrentCircuit(a, b, partial, partialLed);
        Check(!missing.IsSuccess && missing.FeedbackMessage.Contains("entrada B"), missing.FeedbackMessage);

        GateNode sameInput = new GateNode(new AndGate());
        LedNode sameLed = new LedNode();
        sameInput.TryConnectInputA(a);
        sameInput.TryConnectInputB(a);
        sameLed.TryConnect(sameInput);
        var missingB = session.ValidateCurrentCircuit(a, b, sameInput, sameLed);
        Check(!missingB.IsSuccess && missingB.FeedbackMessage.Contains("interruptor B"), missingB.FeedbackMessage);

        SwitchNode c = new SwitchNode();
        GateNode inverted = new GateNode(new AndGate());
        GateNode inverter = new GateNode(new NotGate());
        LedNode invertedLed = new LedNode();
        inverter.TryConnectInputA(a);
        inverted.TryConnectInputA(inverter);
        inverted.TryConnectInputB(c);
        invertedLed.TryConnect(inverted);
        a.SetState(true);
        c.SetState(true);
        var cascadeMismatch = session.ValidateCurrentCircuit(a, c, inverted, invertedLed);
        Check(a.IsOn && c.IsOn, "una tabla fallida restaura los interruptores");
        Check(!cascadeMismatch.IsSuccess, cascadeMismatch.FeedbackMessage);
        Check(cascadeMismatch.FeedbackMessage.Contains("A=0, B=1")
            && cascadeMismatch.FeedbackMessage.Contains("Se esperaba 0")
            && cascadeMismatch.FeedbackMessage.Contains("mostró 1"),
            "la tabla observa la cascada NOT: " + cascadeMismatch.FeedbackMessage);

        session.SelectExercise("or-01");
        GateNode orGate = new GateNode(new OrGate());
        LedNode orOk = new LedNode();
        orGate.TryConnectInputA(a);
        orGate.TryConnectInputB(b);
        orOk.TryConnect(orGate);
        var orSuccess = session.ValidateCurrentCircuit(a, b, orGate, orOk);
        Check(orSuccess.IsSuccess, orSuccess.FeedbackMessage);
    }

    private static void TestWrongGateKeepsTheExercise()
    {
        Section("Una compuerta distinta no cambia la práctica");
        PracticeSessionService session = new PracticeSessionService();
        SwitchNode a = new SwitchNode();
        SwitchNode b = new SwitchNode();

        GateNode and = new GateNode(new AndGate());
        LedNode andLed = new LedNode();
        and.TryConnectInputA(a);
        and.TryConnectInputB(b);
        andLed.TryConnect(and);

        var andOk = session.ValidateCurrentCircuit(a, b, and, andLed);
        Check(andOk.IsSuccess, andOk.FeedbackMessage);
        Check(session.CurrentExercise.Id == "and-01", "aprobar AND no cambia la práctica");

        GateNode or = new GateNode(new OrGate());
        LedNode orLed = new LedNode();
        or.TryConnectInputA(a);
        or.TryConnectInputB(b);
        orLed.TryConnect(or);
        var andPracticeOrGate = session.ValidateCurrentCircuit(a, b, or, orLed);
        Check(!andPracticeOrGate.IsSuccess && andPracticeOrGate.FeedbackMessage.Contains("requiere una compuerta AND"), andPracticeOrGate.FeedbackMessage);
        Check(session.CurrentExercise.Id == "and-01" && session.CurrentExercise.RequiredGateType == "AND", "elegir OR deja activa la práctica AND");

        session.SelectExercise("or-01");
        var orPracticeAndGate = session.ValidateCurrentCircuit(a, b, and, andLed);
        Check(!orPracticeAndGate.IsSuccess && orPracticeAndGate.FeedbackMessage.Contains("requiere una compuerta OR"), orPracticeAndGate.FeedbackMessage);
        Check(session.CurrentExercise.Id == "or-01", "el rechazo no devuelve la práctica a AND");

        session.SelectExercise("not-01");
        GateNode not = new GateNode(new NotGate());
        LedNode notLed = new LedNode();
        not.TryConnectInputA(a);
        notLed.TryConnect(not);
        a.SetState(true);
        bool switchBBefore = b.IsOn;
        var notOk = session.ValidateCurrentCircuit(a, b, not, notLed);
        Check(notOk.IsSuccess && notOk.FeedbackMessage.Contains("NOT A"), notOk.FeedbackMessage);
        Check(a.IsOn && b.IsOn == switchBBefore, "NOT comprueba A=0 y A=1 y restaura A");
        Check(session.CurrentExercise.Id == "not-01", "validar NOT conserva la práctica");

        session.ResetCircuit(a, b, not, notLed);
        Check(session.CurrentExercise.Id == "not-01" && session.CurrentExercise.RequiredGateType == "NOT", "Reiniciar conserva los requisitos");
        Check(!a.IsOn && !b.IsOn && not.InputA == null && notLed.Input == null, "Reiniciar limpia el circuito");

        var stillNot = session.ValidateCurrentCircuit(a, b, and, andLed);
        Check(!stillNot.IsSuccess && stillNot.FeedbackMessage.Contains("requiere una compuerta NOT"), stillNot.FeedbackMessage);
        Check(session.CurrentExercise.Id == "not-01", "después de reiniciar la práctica sigue siendo NOT");
    }

    private static void TestAdvanceConfiguresTheStationGate()
    {
        Section("Siguiente cambia la práctica y su compuerta de estación");
        PracticeSessionService session = new PracticeSessionService();
        Check(session.CurrentExercise.InitialGateType == "AND" && session.CurrentExercise.KeepCompatibleWiring, "AND abre con estación AND y conserva cables compatibles");

        PracticeExercise orExercise = session.AdvanceExercise();
        Check(orExercise.Id == "or-01" && orExercise.InitialGateType == "OR" && orExercise.RequiredGateType == "OR", "Siguiente deja la práctica OR en una estación OR");

        PracticeExercise notExercise = session.AdvanceExercise();
        Check(notExercise.Id == "not-01" && notExercise.InitialGateType == "NOT" && notExercise.UsesSingleInput, "Siguiente deja la práctica NOT en una estación NOT");

        PracticeExercise nandExercise = session.AdvanceExercise();
        Check(nandExercise.Id == "nand-01" && nandExercise.InitialGateType == "NAND", "Siguiente deja la práctica NAND en una estación NAND");

        session.SelectExercise("and-01");
        for (int step = 0; step < session.Exercises.Count; step++)
            session.AdvanceExercise();

        Check(session.CurrentExercise.Id == "and-01", "Siguiente recorre el catálogo y vuelve a AND");
        session.SelectExercise("and-01");
        session.AdvanceExercise();
        SwitchNode a = new SwitchNode();
        SwitchNode b = new SwitchNode();
        GateNode and = new GateNode(new AndGate());
        LedNode led = new LedNode();
        and.TryConnectInputA(a);
        and.TryConnectInputB(b);
        led.TryConnect(and);
        var rejected = session.ValidateCurrentCircuit(a, b, and, led);
        Check(!rejected.IsSuccess && rejected.FeedbackMessage.Contains("requiere una compuerta OR"), rejected.FeedbackMessage);
        Check(session.CurrentExercise.Id == "or-01", "avanzar no aprueba y una AND manual sigue siendo incorrecta en OR");

        PracticeExercise diagnostic = new PracticeExercise(
            id: "diag-01",
            title: "Diagnóstico",
            objective: "Identifica la compuerta que no corresponde.",
            logicConditionText: "LED = A AND B",
            requiredGateType: "AND",
            expectedTruthTable: (left, right) => left && right,
            initialGateType: "OR",
            keepCompatibleWiring: false,
            tasks: PracticeTasks.ForGate(false));
        Check(diagnostic.RequiredGateType == "AND" && diagnostic.InitialGateType == "OR", "una práctica puede abrir con una compuerta distinta de la exigida");
        Check(!diagnostic.KeepCompatibleWiring, "esa práctica puede empezar sin cables");
    }

    private static void TestLessonProgress()
    {
        Section("Tareas guiadas, dependencias y reversión");
        PracticeSessionService session = new PracticeSessionService();
        Check(session.CurrentExercise.ModuleName == "Fundamentos", "AND pertenece a Fundamentos");
        Check(session.CurrentExercise.Tasks.Count == 3, "AND declara tres tareas");
        Check(session.Exercises[1].Tasks.Count == 3 && session.Exercises[2].Tasks.Count == 3, "OR y NOT declaran tres tareas");
        Check(session.CurrentExercise.LogicConditionText == "Y = A AND B", "la condición de AND es Y = A AND B");
        Check(!session.CurrentExercise.ExpectedTruthTable(false, false)
            && !session.CurrentExercise.ExpectedTruthTable(false, true)
            && !session.CurrentExercise.ExpectedTruthTable(true, false)
            && session.CurrentExercise.ExpectedTruthTable(true, true), "tabla AND 00 01 10 11");
        Check(!session.Exercises[1].ExpectedTruthTable(false, false)
            && session.Exercises[1].ExpectedTruthTable(false, true)
            && session.Exercises[1].ExpectedTruthTable(true, false)
            && session.Exercises[1].ExpectedTruthTable(true, true), "tabla OR 00 01 10 11");
        Check(session.Exercises[2].ExpectedTruthTable(false, false)
            && !session.Exercises[2].ExpectedTruthTable(true, false), "tabla NOT 0 y 1");

        LessonProgress progress = new LessonProgress(session.CurrentExercise);
        Check(progress.CompletedCount == 0 && progress.TotalCount == 3 && !progress.IsPracticeComplete, "el progreso inicial es 0/3");
        Check(AllPending(progress), "ninguna tarea empieza completada");

        progress.NoteManualGate("OR");
        progress.NoteManualGate("AND");
        Check(progress.CompletedCount == 0, "la compuerta ya seleccionada no es una tarea de la lección básica");

        progress.NoteValidation(true);
        Check(Find(progress, "check").State == LessonTaskState.Pending, "Comprobar no aprueba un circuito desconectado");

        progress.NoteWiring(true);
        progress.NoteWiring(true);
        Check(Find(progress, "wire").State == LessonTaskState.Completed && progress.CompletedCount == 1, "conectar el circuito completa 1/3");

        progress.NoteManualSwitch("A");
        progress.NoteManualSwitch("A");
        Check(Find(progress, "try").State == LessonTaskState.Pending, "AND no se completa con un solo interruptor");
        progress.NoteManualSwitch("B");
        Check(Find(progress, "try").State == LessonTaskState.Completed && progress.CompletedCount == 2, "probar A y B completa 2/3");

        progress.NoteValidation(true);
        Check(progress.IsPracticeComplete && progress.CompletedCount == 3, "una comprobación correcta cierra 3/3");
        progress.NoteManualGate("AND");
        Check(progress.IsPracticeComplete, "pulsar la compuerta que ya corresponde no invalida la lección");
        progress.NoteManualSwitch("A");
        Check(progress.IsPracticeComplete, "seguir probando conserva la comprobación vigente");

        progress.NoteWiring(false);
        Check(Find(progress, "wire").State == LessonTaskState.Invalidated, "quitar un cable invalida el cableado");
        Check(Find(progress, "try").State == LessonTaskState.Invalidated, "la experimentación depende del cableado");
        Check(Find(progress, "check").State == LessonTaskState.Invalidated, "la aprobación anterior queda invalidada");
        Check(progress.CompletedCount == 0, "el progreso retrocede a 0/3");

        progress.NoteWiring(true);
        Check(Find(progress, "wire").State == LessonTaskState.Completed, "reconectar recupera el cableado");
        Check(Find(progress, "try").State == LessonTaskState.Completed, "la experimentación ya hecha se recupera");
        Check(Find(progress, "check").State == LessonTaskState.Invalidated, "la aprobación exige una comprobación nueva");
        progress.NoteValidation(true);
        Check(progress.IsPracticeComplete, "la comprobación nueva vuelve a aprobar la lección");

        progress.NoteCircuitReset();
        Check(AllPending(progress), "Reiniciar deja las tareas pendientes");
        Check(session.CurrentExercise.Id == "and-01", "Reiniciar conserva la práctica AND");

        session.AdvanceExercise();
        progress.Load(session.CurrentExercise);
        progress.NoteWiring(true);
        Check(session.CurrentExercise.RequiredGateType == "OR", "Siguiente carga la práctica OR");
        Check(Find(progress, "wire").State == LessonTaskState.Completed, "los cables que siguen puestos completan el cableado");
        Check(Find(progress, "try").State == LessonTaskState.Pending && Find(progress, "check").State == LessonTaskState.Pending, "la lección nueva no finge pruebas ni comprobaciones");

        LessonProgress notProgress = new LessonProgress(session.Exercises[2]);
        notProgress.NoteWiring(true);
        notProgress.NoteManualSwitch("B");
        Check(Find(notProgress, "try").State == LessonTaskState.Pending, "NOT ignora el interruptor B");
        notProgress.NoteManualSwitch("A");
        notProgress.NoteValidation(true);
        Check(notProgress.IsPracticeComplete && notProgress.CompletedCount == 3, "NOT se cierra con A, el cableado y Comprobar");

        CheckSizedLesson(2);
        CheckSizedLesson(5);
        CheckSizedLesson(6);
        CheckEmptyLessonRejected();
        CheckCycleRejected();
        CheckValidatorDoesNotCount();
    }

    private static void CheckSizedLesson(int count)
    {
        var tasks = new List<PracticeTaskDefinition>();
        tasks.Add(new PracticeTaskDefinition("wire", "Conecta", "Conecta el circuito.", 1, TaskConditionKind.WireCircuit));
        if (count >= 3)
            tasks.Add(new PracticeTaskDefinition("try", "Prueba", "Prueba los interruptores.", 2, TaskConditionKind.TrySwitches, "wire"));
        if (count >= 4)
            tasks.Add(new PracticeTaskDefinition("gate", "Elige la compuerta", "Selecciona la compuerta pedida.", 4, TaskConditionKind.ConfirmGate));
        if (count >= 5)
            tasks.Add(new PracticeTaskDefinition("review", "Revisa", "Confirma el resultado.", 5, TaskConditionKind.CheckResult, "check"));

        int checkCopies = count - tasks.Count;
        for (int i = 0; i < checkCopies; i++)
        {
            tasks.Add(new PracticeTaskDefinition(
                "check" + (i == 0 ? string.Empty : i.ToString()),
                "Comprueba",
                "Pulsa Comprobar.",
                3 + i,
                TaskConditionKind.CheckResult,
                "wire"));
        }

        PracticeExercise exercise = new PracticeExercise(
            "sized-" + count,
            "Lección de " + count,
            "Objetivo de prueba.",
            "Y = A AND B",
            "AND",
            (left, right) => left && right,
            tasks: tasks);
        LessonProgress sized = new LessonProgress(exercise);
        Check(sized.TotalCount == count && sized.CompletedCount == 0, "una lección de " + count + " empieza en 0/" + count);

        if (count >= 4)
            sized.NoteManualGate("AND");

        sized.NoteWiring(true);
        if (count >= 3)
        {
            sized.NoteManualSwitch("A");
            sized.NoteManualSwitch("B");
        }

        sized.NoteValidation(true);
        Check(sized.CompletedCount == count && sized.IsPracticeComplete, "la lección de " + count + " llega a " + count + "/" + count);

        if (count < 4)
            return;

        sized.NoteManualGate("OR");
        Check(!sized.IsPracticeComplete && Find(sized, "check").State == LessonTaskState.Invalidated, "una compuerta incorrecta invalida la aprobación de la lección de " + count);
        sized.NoteManualGate("AND");
        sized.NoteValidation(true);
        Check(sized.IsPracticeComplete, "volver a la compuerta pedida y comprobar recupera la lección de " + count);
    }

    private static void CheckEmptyLessonRejected()
    {
        bool rejected = false;
        try
        {
            PracticeTaskDefinition.ValidateSet(new List<PracticeTaskDefinition>());
        }
        catch (ArgumentException)
        {
            rejected = true;
        }

        Check(rejected, "una lección sin tareas se rechaza");
    }

    private static void CheckCycleRejected()
    {
        bool cycle = false;
        try
        {
            var loop = new List<PracticeTaskDefinition>
            {
                new PracticeTaskDefinition("a", "A", "A", 1, TaskConditionKind.WireCircuit, "b"),
                new PracticeTaskDefinition("b", "B", "B", 2, TaskConditionKind.CheckResult, "a")
            };
            PracticeTaskDefinition.ValidateSet(loop);
        }
        catch (ArgumentException)
        {
            cycle = true;
        }

        Check(cycle, "un ciclo de dependencias se rechaza");
    }

    private static void CheckValidatorDoesNotCount()
    {
        PracticeSessionService session = new PracticeSessionService();
        LessonProgress progress = new LessonProgress(session.CurrentExercise);
        SwitchNode a = new SwitchNode();
        SwitchNode b = new SwitchNode();
        GateNode and = new GateNode(new AndGate());
        LedNode led = new LedNode();
        and.TryConnectInputA(a);
        and.TryConnectInputB(b);
        led.TryConnect(and);
        a.SetState(true);

        var success = session.ValidateCurrentCircuit(a, b, and, led);
        progress.NoteWiring(true);
        progress.NoteValidation(success.IsSuccess);
        Check(success.IsSuccess, success.FeedbackMessage);
        Check(a.IsOn && !b.IsOn, "el validador restaura los interruptores");
        Check(Find(progress, "try").State == LessonTaskState.Pending, "la tabla de verdad no cuenta como prueba manual");
        Check(Find(progress, "check").State == LessonTaskState.Completed, "la comprobación sí registra el resultado");
        Check(SubscriberCount(and) == 1, "validar no duplica la suscripción del LED");

        and.DisconnectAll();
        led.Disconnect();
        progress.NoteWiring(false);
        progress.NoteValidation(false);
        Check(Find(progress, "wire").State == LessonTaskState.Invalidated, "un circuito incompleto invalida el cableado");
        Check(Find(progress, "check").State == LessonTaskState.Invalidated, "un circuito incompleto no conserva la aprobación");
    }

    private static TaskStatus Find(LessonProgress progress, string id)
    {
        for (int i = 0; i < progress.Tasks.Count; i++)
        {
            if (progress.Tasks[i].Id == id)
                return progress.Tasks[i];
        }

        throw new InvalidOperationException("No está la tarea " + id);
    }

    private static bool AllPending(LessonProgress progress)
    {
        for (int i = 0; i < progress.Tasks.Count; i++)
        {
            if (progress.Tasks[i].State != LessonTaskState.Pending)
                return false;
        }

        return true;
    }

    private static void TestNotExercise()
    {
        Section("NOT 0 -> 1 y 1 -> 0");
        PracticeSessionService session = new PracticeSessionService();
        session.SelectExercise("not-01");
        Check(session.CurrentExercise.UsesSingleInput, "NOT usa una sola entrada");

        SwitchNode a = new SwitchNode();
        SwitchNode b = new SwitchNode();
        GateNode not = new GateNode(new NotGate());
        LedNode led = new LedNode();
        Check(not.TryConnectInputA(a).IsValid, "NOT recibe A");
        Check(led.TryConnect(not).IsValid, "LED recibe NOT");
        a.SetState(true);
        b.SetState(true);

        var success = session.ValidateCurrentCircuit(a, b, not, led);
        Check(success.IsSuccess, success.FeedbackMessage);
        Check(a.IsOn && b.IsOn, "la tabla de NOT restaura A y no toca B");

        a.SetState(false);
        Check(not.GetSignal() && led.IsLit, "0 -> 1");
        a.SetState(true);
        Check(!not.GetSignal() && !led.IsLit, "1 -> 0");

        GateNode open = new GateNode(new NotGate());
        LedNode openLed = new LedNode();
        openLed.TryConnect(open);
        var missing = session.ValidateCurrentCircuit(a, b, open, openLed);
        Check(!missing.IsSuccess && missing.FeedbackMessage.Contains("0 de 1"), missing.FeedbackMessage);

        session.SelectExercise("and-01");
        var wrong = session.ValidateCurrentCircuit(a, b, not, led);
        Check(!wrong.IsSuccess && wrong.FeedbackMessage.Contains("requiere una compuerta AND"), wrong.FeedbackMessage);
    }

    private static void TestReplacingGateDropsOldSubscriptions()
    {
        Section("Sustituir el nodo no deja suscriptores anteriores");
        SwitchNode a = new SwitchNode();
        SwitchNode b = new SwitchNode();
        GateNode previous = new GateNode(new AndGate());
        LedNode led = new LedNode();
        Check(ConnectBinary(previous, a, b, led), "cableado AND");
        a.SetState(true);
        b.SetState(true);
        Check(led.IsLit, "AND 11 -> 1");
        Check(SubscriberCount(previous) == 1, "el LED es el único suscriptor");

        ISignalSource keptA = previous.InputA;
        ISignalSource keptB = previous.InputB;
        previous.DisconnectAll();
        GateNode current = new GateNode(new OrGate());
        Check(current.TryConnectInputA(keptA).IsValid, "OR conserva A");
        Check(current.TryConnectInputB(keptB).IsValid, "OR conserva B");
        Check(led.ReplaceInput(current).IsValid, "el LED pasa a OR");
        Check(SubscriberCount(previous) == 0, "AND ya no tiene suscriptores");
        Check(ReferenceEquals(led.Input, current), "el LED apunta al nodo vigente");

        a.SetState(false);
        b.SetState(false);
        Check(!led.IsLit, "OR 00 -> 0");
        b.SetState(true);
        Check(led.IsLit, "OR 01 -> 1");
        b.SetState(false);
        a.SetState(true);
        Check(led.IsLit, "OR 10 -> 1");
        b.SetState(true);
        Check(led.IsLit, "OR 11 -> 1");

        previous.TryConnectInputA(a);
        previous.TryConnectInputB(b);
        Check(previous.GetSignal(), "el nodo AND anterior sigue calculando 11");
        Check(SubscriberCount(previous) == 0, "reconectar AND no revive al LED");
        Check(ReferenceEquals(led.Input, current), "el LED sigue en OR");

        ISignalSource notA = current.InputA;
        current.DisconnectAll();
        GateNode not = new GateNode(new NotGate());
        Check(not.TryConnectInputA(notA).IsValid, "NOT conserva A");
        Check(not.InputB == null, "NOT no arrastra B");
        Check(!not.TryConnectInputB(b).IsValid && not.InputB == null, "NOT rechaza un cable nuevo en B");
        Check(led.ReplaceInput(not).IsValid, "el LED pasa a NOT");
        Check(SubscriberCount(current) == 0, "OR ya no tiene suscriptores");

        a.SetState(false);
        Check(led.IsLit, "NOT 0 -> 1 después del reemplazo");
        a.SetState(true);
        Check(!led.IsLit, "NOT 1 -> 0 después del reemplazo");
        Check(SubscriberCount(not) == 1, "NOT tiene un solo suscriptor, el LED");
    }

    private static void TestDirectSwitchIsRejectedWithoutMutating()
    {
        Section("Switch directo al LED");
        PracticeSessionService session = new PracticeSessionService();
        session.SelectExercise("and-01");
        SwitchNode a = new SwitchNode();
        SwitchNode b = new SwitchNode();
        a.SetState(true);
        b.SetState(true);
        GateNode and = new GateNode(new AndGate());
        LedNode led = new LedNode();
        and.TryConnectInputA(a);
        and.TryConnectInputB(b);
        led.TryConnect(a);

        var result = session.ValidateCurrentCircuit(a, b, and, led);
        Check(!result.IsSuccess && result.FeedbackMessage.Contains("directamente"), result.FeedbackMessage);
        Check(a.IsOn && b.IsOn, "el rechazo estructural no mueve los interruptores");
        Check(led.IsLit, "el LED sigue mostrando el interruptor, no una combinación de prueba");
    }

    private static void TestResetCircuit()
    {
        Section("ResetCircuit");
        PracticeSessionService session = new PracticeSessionService();
        SwitchNode a = new SwitchNode();
        SwitchNode b = new SwitchNode();
        GateNode and = new GateNode(new AndGate());
        LedNode led = new LedNode();
        a.SetState(true);
        b.SetState(true);
        and.TryConnectInputA(a);
        and.TryConnectInputB(b);
        led.TryConnect(and);
        Check(led.IsLit, "el circuito está encendido antes del reset");

        session.ResetCircuit(a, b, and, led);
        Check(!a.IsOn && !b.IsOn, "los interruptores quedan apagados");
        Check(and.InputA == null && and.InputB == null && led.Input == null, "no quedan cables");
        Check(!led.IsLit && !and.GetSignal(), "la salida queda apagada");

        a.SetState(true);
        b.SetState(true);
        Check(!led.IsLit, "sin cables, los interruptores ya no encienden el LED");

        var afterReset = session.ValidateCurrentCircuit(a, b, and, led);
        Check(!afterReset.IsSuccess && afterReset.FeedbackMessage.Contains("no tiene una fuente"), afterReset.FeedbackMessage);
    }

    private static bool ConnectBinary(GateNode gate, SwitchNode a, SwitchNode b, LedNode led)
    {
        return gate.TryConnectInputA(a).IsValid
            && gate.TryConnectInputB(b).IsValid
            && led.TryConnect(gate).IsValid;
    }

    private static int SubscriberCount(object source)
    {
        FieldInfo field = source.GetType().GetField(
            "OnSignalChanged",
            BindingFlags.Instance | BindingFlags.NonPublic);
        if (field == null)
            throw new InvalidOperationException("No se encontró el campo del evento OnSignalChanged.");

        Delegate handler = field.GetValue(source) as Delegate;
        if (handler == null)
            return 0;

        return handler.GetInvocationList().Length;
    }

    private static void Section(string title)
    {
        Console.WriteLine("");
        Console.WriteLine(title);
    }

    private static void TestSevenGateTables()
    {
        Section("Tablas de verdad de las siete compuertas");
        CheckBinaryTable(new AndGate(), (a, b) => a && b, "AND");
        CheckBinaryTable(new OrGate(), (a, b) => a || b, "OR");
        CheckBinaryTable(new NandGate(), (a, b) => !(a && b), "NAND");
        CheckBinaryTable(new NorGate(), (a, b) => !(a || b), "NOR");
        CheckBinaryTable(new XorGate(), (a, b) => a != b, "XOR");
        CheckBinaryTable(new XnorGate(), (a, b) => a == b, "XNOR");

        GateNode not = new GateNode(new NotGate());
        SwitchNode a = new SwitchNode();
        SwitchNode b = new SwitchNode();
        LedNode led = new LedNode();
        Check(not.RequiredInputCount == 1, "NOT pide una entrada");
        Check(not.TryConnectInputA(a).IsValid, "NOT acepta A");
        Check(!not.TryConnectInputB(b).IsValid && not.InputB == null, "NOT no tiene Input B");
        Check(led.TryConnect(not).IsValid, "el LED escucha a NOT");
        a.SetState(false);
        Check(led.IsLit, "NOT 0 -> 1");
        a.SetState(true);
        Check(!led.IsLit, "NOT 1 -> 0");
        Check(SubscriberCount(not) == 1, "NOT conserva un solo suscriptor");
    }

    private static void CheckBinaryTable(ILogicGate gate, Func<bool, bool, bool> expected, string name)
    {
        GateNode node = new GateNode(gate);
        SwitchNode a = new SwitchNode();
        SwitchNode b = new SwitchNode();
        LedNode led = new LedNode();
        Check(node.RequiredInputCount == 2, name + " pide dos entradas");
        Check(node.TryConnectInputA(a).IsValid && node.TryConnectInputB(b).IsValid, name + " acepta A y B");
        Check(led.TryConnect(node).IsValid, name + " alimenta el LED");

        bool[,] rows = { { false, false }, { false, true }, { true, false }, { true, true } };
        for (int i = 0; i < 4; i++)
        {
            bool inputA = rows[i, 0];
            bool inputB = rows[i, 1];
            a.SetState(inputA);
            b.SetState(inputB);
            bool want = expected(inputA, inputB);
            Check(node.GetSignal() == want && led.IsLit == want, name + " " + BitText(inputA) + BitText(inputB) + " -> " + BitText(want));
        }

        Check(SubscriberCount(node) == 1, name + " no duplica la suscripción del LED");
        Check(gate.Evaluate(null) == false && gate.Evaluate(new bool[0]) == false, name + " sin entradas no emite señal");
    }

    private static void TestGateSubstitutionKeepsCompatibleInputs()
    {
        Section("Sustituir AND por XOR conserva A y B; NOT suelta B");
        SwitchNode a = new SwitchNode();
        SwitchNode b = new SwitchNode();
        GateNode and = new GateNode(new AndGate());
        LedNode led = new LedNode();
        Check(and.TryConnectInputA(a).IsValid && and.TryConnectInputB(b).IsValid && led.TryConnect(and).IsValid, "cableado AND de partida");

        ISignalSource keptA = and.InputA;
        ISignalSource keptB = and.InputB;
        and.DisconnectAll();
        GateNode xor = new GateNode(new XorGate());
        Check(xor.TryConnectInputA(keptA).IsValid && xor.TryConnectInputB(keptB).IsValid, "XOR conserva las dos entradas");
        Check(led.ReplaceInput(xor).IsValid, "el LED pasa a XOR");
        Check(SubscriberCount(and) == 0 && SubscriberCount(xor) == 1, "AND ya no tiene suscriptores");
        a.SetState(true);
        b.SetState(false);
        Check(led.IsLit, "XOR 10 -> 1 tras el reemplazo");
        b.SetState(true);
        Check(!led.IsLit, "XOR 11 -> 0 tras el reemplazo");

        GateNode not = new GateNode(new NotGate());
        Check(not.TryConnectInputA(keptA).IsValid, "NOT conserva A");
        Check(!not.TryConnectInputB(keptB).IsValid && not.InputB == null, "NOT suelta B");
        Check(led.ReplaceInput(not).IsValid && SubscriberCount(xor) == 0 && SubscriberCount(not) == 1, "el reemplazo no deja suscriptores duplicados");
    }

    private static void TestCompoundNetworks()
    {
        Section("Redes de dos y tres compuertas");
        PracticeSessionService session = new PracticeSessionService();
        int fundamentals = 0;
        int applied = 0;
        for (int i = 0; i < session.Exercises.Count; i++)
        {
            if (session.Exercises[i].ModuleName == "Fundamentos")
                fundamentals++;
            if (session.Exercises[i].ModuleName == "Aplicación Real")
                applied++;
        }

        Check(fundamentals == 7 && applied == 3, "el catálogo separa Fundamentos y Aplicación Real");
        int diagnosis = 0;
        for (int i = 0; i < session.Exercises.Count; i++)
        {
            if (session.Exercises[i].ModuleName == "Diagnóstico")
                diagnosis++;
        }

        Check(diagnosis == 3, "Diagnóstico tiene tres prácticas");
        session.SelectExercise("app-nand-01");
        Check(session.CurrentExercise.Structure != null && session.CurrentExercise.Structure.Modules.Count == 2, "la NAND compuesta exige dos módulos");
        Check(!session.CurrentExercise.KeepCompatibleWiring, "la práctica compuesta empieza sin cables heredados");

        SwitchNode a = new SwitchNode();
        SwitchNode b = new SwitchNode();
        a.SetState(true);
        bool originalB = b.IsOn;
        GateNode and = new GateNode(new AndGate());
        GateNode not = new GateNode(new NotGate());
        LedNode led = new LedNode();
        Check(and.TryConnectInputA(a).IsValid && and.TryConnectInputB(b).IsValid, "AND recibe A y B");
        Check(not.TryConnectInputA(and).IsValid, "NOT recibe la salida de AND");
        Check(led.TryConnect(not).IsValid, "el LED recibe la NOT");
        var cycle = and.ReplaceInputA(not);
        Check(!cycle.IsValid && ReferenceEquals(and.InputA, a), "un ciclo AND-NOT se rechaza y conserva el cable");

        var station = new List<StationGate>
        {
            new StationGate("m1", and),
            new StationGate("m2", not)
        };
        var built = session.ValidateCurrentCircuit(a, b, station, led);
        Check(built.IsSuccess, built.FeedbackMessage);
        Check(a.IsOn && b.IsOn == originalB, "la tabla compuesta restaura los interruptores");
        Check(SubscriberCount(and) == 1 && SubscriberCount(not) == 1, "cada compuerta conserva un suscriptor");

        LessonProgress progress = new LessonProgress(session.CurrentExercise);
        progress.NoteWiring(true);
        progress.NoteValidation(true);
        Check(Find(progress, "try").State == LessonTaskState.Pending, "la tabla interna no cuenta como prueba manual");
        progress.NoteWiring(false);
        Check(Find(progress, "wire").State == LessonTaskState.Invalidated, "quitar un cable de la red invalida el cableado");

        GateNode integrated = new GateNode(new NandGate());
        LedNode integratedLed = new LedNode();
        integrated.TryConnectInputA(a);
        integrated.TryConnectInputB(b);
        integratedLed.TryConnect(integrated);
        var chip = session.ValidateCurrentCircuit(a, b, new List<StationGate> { new StationGate("m1", integrated) }, integratedLed);
        Check(!chip.IsSuccess && chip.FeedbackMessage.Contains("debe ser AND"), chip.FeedbackMessage);

        GateNode onlyAnd = new GateNode(new AndGate());
        LedNode onlyLed = new LedNode();
        onlyAnd.TryConnectInputA(a);
        onlyAnd.TryConnectInputB(b);
        onlyLed.TryConnect(onlyAnd);
        var missingNot = session.ValidateCurrentCircuit(a, b, new List<StationGate> { new StationGate("m1", onlyAnd) }, onlyLed);
        Check(!missingNot.IsSuccess && missingNot.FeedbackMessage.Contains("m2"), missingNot.FeedbackMessage);

        GateNode wrong = new GateNode(new NandGate());
        wrong.TryConnectInputA(a);
        wrong.TryConnectInputB(b);
        GateNode trailingNot = new GateNode(new NotGate());
        trailingNot.TryConnectInputA(wrong);
        LedNode wrongLed = new LedNode();
        wrongLed.TryConnect(trailingNot);
        var wrongType = session.ValidateCurrentCircuit(
            a,
            b,
            new List<StationGate> { new StationGate("m1", wrong), new StationGate("m2", trailingNot) },
            wrongLed);
        Check(!wrongType.IsSuccess && wrongType.FeedbackMessage.Contains("debe ser AND"), wrongType.FeedbackMessage);
        Check(session.CurrentExercise.Id == "app-nand-01", "rechazar la estructura no cambia la práctica");

        and.DisconnectInputB();
        var incomplete = session.ValidateCurrentCircuit(a, b, station, led);
        Check(!incomplete.IsSuccess && incomplete.FeedbackMessage.Contains("no tiene cable"), incomplete.FeedbackMessage);

        session.SelectExercise("app-nor-01");
        GateNode or = new GateNode(new OrGate());
        GateNode norNot = new GateNode(new NotGate());
        LedNode norLed = new LedNode();
        or.TryConnectInputA(a);
        or.TryConnectInputB(b);
        norNot.TryConnectInputA(or);
        norLed.TryConnect(norNot);
        var nor = session.ValidateCurrentCircuit(
            a,
            b,
            new List<StationGate> { new StationGate("m1", or), new StationGate("m2", norNot) },
            norLed);
        Check(nor.IsSuccess, nor.FeedbackMessage);
        a.SetState(false);
        b.SetState(false);
        Check(norLed.IsLit, "NOR compuesta 00 -> 1");
        a.SetState(true);
        Check(!norLed.IsLit, "NOR compuesta 10 -> 0");

        session.SelectExercise("app-branch-01");
        SwitchNode branchA = new SwitchNode();
        SwitchNode branchB = new SwitchNode();
        GateNode branchAnd = new GateNode(new AndGate());
        GateNode branchNot = new GateNode(new NotGate());
        GateNode branchOr = new GateNode(new OrGate());
        LedNode branchLed = new LedNode();
        Check(branchAnd.TryConnectInputA(branchA).IsValid && branchAnd.TryConnectInputB(branchB).IsValid, "la AND de la rama recibe A y B");
        Check(branchNot.TryConnectInputA(branchA).IsValid, "la NOT comparte el interruptor A");
        Check(branchOr.TryConnectInputA(branchAnd).IsValid && branchOr.TryConnectInputB(branchNot).IsValid, "la OR reúne AND y NOT");
        Check(branchLed.TryConnect(branchOr).IsValid, "el LED recibe la OR");
        var branch = session.ValidateCurrentCircuit(
            branchA,
            branchB,
            new List<StationGate>
            {
                new StationGate("m1", branchAnd),
                new StationGate("m2", branchNot),
                new StationGate("m3", branchOr)
            },
            branchLed);
        Check(branch.IsSuccess, branch.FeedbackMessage);
        Check(SubscriberCount(branchA) == 2, "el interruptor A alimenta dos compuertas sin duplicar una misma entrada");
        branchA.SetState(true);
        branchB.SetState(false);
        Check(!branchLed.IsLit, "la rama 10 -> 0");
        branchB.SetState(true);
        Check(branchLed.IsLit, "la rama 11 -> 1");

        var gates = new List<GateNode> { branchAnd, branchNot, branchOr };
        session.ResetCircuit(branchA, branchB, gates, branchLed);
        Check(session.CurrentExercise.Id == "app-branch-01", "Reiniciar conserva la práctica compuesta");
        Check(!branchA.IsOn && !branchB.IsOn && branchLed.Input == null && branchAnd.InputA == null, "Reiniciar suelta la red");
    }

    private static void TestStationLayout()
    {
        Section("Distribución dentro de la placa");
        // Placa de la escena: cubo 1.55 x 0.95 m, centrado en PracticeLab.
        // Mesa: cubo 2 x 1 m. Los spans salen de los pines medidos en la escena.
        StationLayout.Area board = StationLayout.Area.FromCenter(0f, 0f, 0.775f, 0.475f);
        StationLayout.Area table = StationLayout.Area.FromCenter(0f, 0f, 1f, 0.5f);
        StationLayout.Span gate = new StationLayout.Span { Left = 1.016f, Right = 1.026f, Near = 0.45f, Far = 0.45f };
        StationLayout.Span led = new StationLayout.Span { Left = 0.105f, Right = 0.061f, Near = 0.04f, Far = 0.04f };
        StationLayout.Span sw = new StationLayout.Span { Left = 0.09f, Right = 0.216f, Near = 0.08f, Far = 0.08f };

        CheckContained("AND", ArrangeLesson(board, table, gate, led, sw, null, 1));
        CheckContained("NOT", ArrangeLesson(board, table, gate, led, sw, null, 1));
        StationLayout.Plan and = ArrangeLesson(board, table, gate, led, sw, null, 1);
        Check(Math.Abs(and.LedX - 0.45f) < 0.001f && Math.Abs(and.GateX[0]) < 0.001f, "una compuerta conserva el LED y la compuerta de la escena");
        Check(Math.Abs(and.Board.MaxX - 0.775f) < 0.001f, "una compuerta no ensancha la placa");

        CheckContained("NAND con AND y NOT", ArrangeLesson(board, table, gate, led, sw, CircuitStructure.NandFromGates(), 2));
        CheckContained("NOR con OR y NOT", ArrangeLesson(board, table, gate, led, sw, CircuitStructure.NorFromGates(), 2));
        StationLayout.Plan branch = ArrangeLesson(board, table, gate, led, sw, CircuitStructure.AndOrNotBranch(), 3);
        CheckContained("tres compuertas en paralelo", branch);
        Check(Math.Abs(branch.GateZ[0] - branch.GateZ[1]) > 0.12f, "las dos ramas no comparten el mismo carril");
        Check(Math.Abs(branch.GateX[0] - branch.GateX[2]) > 0.05f, "la compuerta que reúne las ramas queda en otra columna");

        StationLayout.Plan diagnosis = ArrangeLesson(board, table, gate, led, sw, null, 1);
        CheckContained("diagnóstico de una compuerta", diagnosis);
        StationLayout.Plan diagnosisNet = ArrangeLesson(board, table, gate, led, sw, CircuitStructure.NandFromGates(), 2);
        CheckContained("diagnóstico de dos módulos", diagnosisNet);
        StationLayout.Plan again = ArrangeLesson(board, table, gate, led, sw, CircuitStructure.NandFromGates(), 2);
        Check(Math.Abs(again.LedX - diagnosisNet.LedX) < 0.0001f && Math.Abs(again.GateX[0] - diagnosisNet.GateX[0]) < 0.0001f, "Reiniciar repite la misma distribución");

        StationLayout.Plan fundamentals = ArrangeLesson(board, table, gate, led, sw, null, 1);
        Check(Math.Abs(fundamentals.LedX - 0.45f) < 0.001f, "volver a Fundamentos devuelve el LED a su sitio");
        Check(diagnosisNet.LedX + led.Right <= diagnosisNet.Board.MaxX - 0.04f, "el LED de dos módulos no sale de la placa");
        Check(diagnosisNet.Board.MaxX <= table.MaxX - 0.01f, "la placa ensanchada sigue sobre la mesa");
    }

    private static StationLayout.Plan ArrangeLesson(
        StationLayout.Area board,
        StationLayout.Area table,
        StationLayout.Span gate,
        StationLayout.Span led,
        StationLayout.Span sw,
        CircuitStructure structure,
        int count)
    {
        int[] columns = new int[count];
        float[] lanes = new float[count];
        StationLayout.AssignColumns(structure, count, columns, lanes);
        return StationLayout.Arrange(
            board,
            table,
            gate,
            led,
            sw,
            -0.45f,
            0.18f,
            -0.45f,
            -0.18f,
            0f,
            0f,
            0.45f,
            0f,
            0.25f,
            count,
            columns,
            lanes,
            0.2f,
            0.14f,
            0.08f,
            0.055f,
            0.26f,
            0.045f);
    }

    private static void CheckContained(string name, StationLayout.Plan plan)
    {
        Check(plan.Fits, name + " cabe en la placa");
        if (!plan.Fits)
            return;

        StationLayout.Span gate = new StationLayout.Span { Left = 1.016f, Right = 1.026f, Near = 0.45f, Far = 0.45f };
        StationLayout.Span led = new StationLayout.Span { Left = 0.105f, Right = 0.061f, Near = 0.04f, Far = 0.04f };
        StationLayout.Span sw = new StationLayout.Span { Left = 0.09f, Right = 0.216f, Near = 0.08f, Far = 0.08f };
        const float margin = 0.045f;
        Check(StationLayout.Inside(plan.Board, plan.SwitchAX, plan.SwitchAZ, sw, 1f, margin), name + ": interruptor A dentro");
        Check(StationLayout.Inside(plan.Board, plan.SwitchBX, plan.SwitchBZ, sw, 1f, margin), name + ": interruptor B dentro");
        Check(StationLayout.Inside(plan.Board, plan.LedX, plan.LedZ, led, 1f, margin), name + ": LED dentro");
        for (int i = 0; i < plan.GateX.Length; i++)
            Check(StationLayout.Inside(plan.Board, plan.GateX[i], plan.GateZ[i], gate, plan.GateScale, margin), name + ": módulo " + (i + 1) + " dentro");

        if (plan.GateX.Length > 1)
        {
            for (int i = 0; i < plan.GateX.Length; i++)
            {
                for (int other = i + 1; other < plan.GateX.Length; other++)
                {
                    Check(
                        StationLayout.Separated(plan.GateX[i], plan.GateZ[i], gate, plan.GateScale, plan.GateX[other], plan.GateZ[other], gate, plan.GateScale, 0.05f),
                        name + ": los módulos " + (i + 1) + " y " + (other + 1) + " no se solapan");
                }
            }
        }
    }

    private static void TestDiagnosis()
    {
        Section("Diagnóstico: fallo inicial, corrección y submódulos");
        PracticeSessionService session = new PracticeSessionService();
        session.SelectExercise("app-branch-01");
        PracticeExercise entered = session.AdvanceExercise();
        Check(entered.Id == "diag-gate-01" && entered.ModuleName == "Diagnóstico", "Siguiente entra a Diagnóstico al terminar Aplicación Real");
        Check(session.IndexInModule(entered) == 1 && session.CountInModule("Diagnóstico") == 3, "Diagnóstico muestra 1 de 3");

        PracticeExercise wrongGate = session.CurrentExercise;
        Check(wrongGate.RequiredGateType == "AND" && wrongGate.InitialGateType == "OR", "Diagnóstico 01 exige AND y abre con OR");
        Check(wrongGate.Preset != null && wrongGate.Preset.WireSwitches && wrongGate.Preset.WireLed && !wrongGate.Preset.Omits("m1", "A"), "Diagnóstico 01 precarga los cables");
        Check(wrongGate.Tasks.Count == 2, "Diagnóstico 01 tiene dos tareas");

        SwitchNode a = new SwitchNode();
        SwitchNode b = new SwitchNode();
        a.SetState(true);
        GateNode or = new GateNode(new OrGate());
        LedNode led = new LedNode();
        or.TryConnectInputA(a);
        or.TryConnectInputB(b);
        led.TryConnect(or);
        var faulty = session.ValidateCurrentCircuit(a, b, or, led);
        Check(!faulty.IsSuccess && faulty.FeedbackMessage.Contains("requiere una compuerta AND"), faulty.FeedbackMessage);
        Check(session.CurrentExercise.Id == "diag-gate-01", "el fallo no cambia la práctica");

        GateNode and = new GateNode(new AndGate());
        LedNode fixedLed = new LedNode();
        and.TryConnectInputA(a);
        and.TryConnectInputB(b);
        fixedLed.TryConnect(and);
        var corrected = session.ValidateCurrentCircuit(a, b, and, fixedLed);
        Check(corrected.IsSuccess, corrected.FeedbackMessage);
        Check(a.IsOn, "comprobar restaura el interruptor A");

        LessonProgress progress = new LessonProgress(wrongGate);
        progress.NoteManualGate("OR");
        Check(Find(progress, "gate").State == LessonTaskState.Pending, "la OR inicial no cuenta como corrección");
        progress.NoteValidation(true);
        Check(Find(progress, "check").State == LessonTaskState.Pending, "comprobar no cierra si la compuerta sigue mal");
        progress.NoteManualGate("AND");
        progress.NoteValidation(true);
        Check(progress.IsPracticeComplete, "cambiar a AND y comprobar cierra Diagnóstico 01");
        progress.NoteCircuitReset();
        Check(Find(progress, "gate").State == LessonTaskState.Pending && !progress.IsPracticeComplete, "Reiniciar deja otra vez pendiente la corrección");
        Check(session.CurrentExercise.InitialGateType == "OR" && session.CurrentExercise.Preset.WireLed, "Reiniciar conserva el fallo inicial de la práctica");

        session.SelectExercise("diag-wire-01");
        PracticeExercise missing = session.CurrentExercise;
        Check(missing.InitialGateType == "OR" && missing.Preset.Omits("m1", "B"), "Diagnóstico 02 abre en OR sin la entrada B");
        GateNode partial = new GateNode(new OrGate());
        LedNode partialLed = new LedNode();
        partial.TryConnectInputA(a);
        partialLed.TryConnect(partial);
        var open = session.ValidateCurrentCircuit(a, b, partial, partialLed);
        Check(!open.IsSuccess && open.FeedbackMessage.Contains("entrada B"), open.FeedbackMessage);
        partial.TryConnectInputB(b);
        var closed = session.ValidateCurrentCircuit(a, b, partial, partialLed);
        Check(closed.IsSuccess, closed.FeedbackMessage);

        session.SelectExercise("diag-net-01");
        PracticeExercise broken = session.CurrentExercise;
        Check(broken.InitialModuleTypes != null && broken.InitialModuleTypes[1] == "OR", "Diagnóstico 03 abre el segundo módulo en OR");
        Check(broken.Structure.Modules[1].GateType == "NOT", "la práctica sigue exigiendo NOT");
        GateNode sourceAnd = new GateNode(new AndGate());
        GateNode wrongOr = new GateNode(new OrGate());
        LedNode netLed = new LedNode();
        sourceAnd.TryConnectInputA(a);
        sourceAnd.TryConnectInputB(b);
        wrongOr.TryConnectInputA(sourceAnd);
        netLed.TryConnect(wrongOr);
        var badNet = session.ValidateCurrentCircuit(
            a,
            b,
            new List<StationGate> { new StationGate("m1", sourceAnd), new StationGate("m2", wrongOr) },
            netLed);
        Check(!badNet.IsSuccess && badNet.FeedbackMessage.Contains("debe ser NOT"), badNet.FeedbackMessage);

        GateNode fixedNot = new GateNode(new NotGate());
        wrongOr.DisconnectAll();
        fixedNot.TryConnectInputA(sourceAnd);
        netLed.ReplaceInput(fixedNot);
        var goodNet = session.ValidateCurrentCircuit(
            a,
            b,
            new List<StationGate> { new StationGate("m1", sourceAnd), new StationGate("m2", fixedNot) },
            netLed);
        Check(goodNet.IsSuccess, goodNet.FeedbackMessage);
        Check(SubscriberCount(sourceAnd) == 1 && SubscriberCount(fixedNot) == 1, "la corrección no duplica suscriptores");

        session.SelectExercise("diag-net-01");
        PracticeExercise wrapped = session.AdvanceExercise();
        Check(wrapped.Id == "and-01" && wrapped.ModuleName == "Fundamentos", "al terminar Diagnóstico, Siguiente vuelve a Fundamentos");
    }

    private static string BitText(bool value)
    {
        return value ? "1" : "0";
    }

    private static void Check(bool condition, string message)
    {
        if (condition)
        {
            Console.WriteLine("  OK   " + message);
            return;
        }

        _failures++;
        Console.WriteLine("  FAIL " + message);
    }

    private static void TestSharedSignal()
    {
        Section("Señal compartida");
        PracticeSessionService session = new PracticeSessionService();
        session.SelectExercise("app-branch-01");
        SwitchNode a = new SwitchNode();
        SwitchNode b = new SwitchNode();
        GateNode and = new GateNode(new AndGate());
        GateNode not = new GateNode(new NotGate());
        GateNode or = new GateNode(new OrGate());
        LedNode led = new LedNode();
        var station = new List<StationGate>
        {
            new StationGate("m1", and),
            new StationGate("m2", not),
            new StationGate("m3", or)
        };

        and.TryConnectInputA(b);
        and.TryConnectInputB(a);
        not.TryConnectInputA(a);
        or.TryConnectInputA(not);
        or.TryConnectInputB(and);
        led.TryConnect(or);

        var swapped = session.ValidateCurrentCircuit(a, b, station, led);
        Check(swapped.IsSuccess, swapped.FeedbackMessage);
        Check(SubscriberCount(a) == 2, "el interruptor A sigue alimentando dos entradas");
        a.SetState(true);
        b.SetState(false);
        Check(!led.IsLit, "10 -> 0 con las entradas conmutativas intercambiadas");
        a.SetState(false);
        b.SetState(false);
        Check(led.IsLit, "00 -> 1");
        b.SetState(true);
        Check(led.IsLit, "01 -> 1");
        a.SetState(true);
        Check(led.IsLit, "11 -> 1");

        not.DisconnectAll();
        not.TryConnectInputA(b);
        var wrongNot = session.InspectStructure(a, b, station, led);
        Check(!wrongNot.IsValid && wrongNot.FeedbackMessage.Contains("m2"), wrongNot.FeedbackMessage);

        not.DisconnectAll();
        not.TryConnectInputA(a);
        and.DisconnectAll();
        var missing = session.InspectStructure(a, b, station, led);
        Check(!missing.IsValid && missing.FeedbackMessage.Contains("no tiene cable"), missing.FeedbackMessage);

        and.TryConnectInputA(a);
        and.TryConnectInputB(b);
        var restored = session.InspectStructure(a, b, station, led);
        Check(restored.IsValid, restored.FeedbackMessage);

        LessonProgress progress = new LessonProgress(session.CurrentExercise);
        progress.NoteWiring(restored.IsValid);
        Check(progress.CompletedCount == 1, "el cableado correcto completa la primera tarea");
        progress.NoteWiring(false);
        Check(progress.Tasks[0].State == LessonTaskState.Invalidated, "desconectar invalida el cableado");
        progress.NoteWiring(true);
        Check(progress.Tasks[0].State == LessonTaskState.Completed, "reconectar recupera el cableado");
        Check(!progress.IsPracticeComplete, "la aprobación espera las tareas restantes");

        GateNode integrated = new GateNode(new NandGate());
        var disguised = session.InspectStructure(
            a,
            b,
            new List<StationGate> { new StationGate("m1", integrated) },
            led);
        Check(!disguised.IsValid && disguised.FeedbackMessage.Contains("AND"), disguised.FeedbackMessage);

        string report = session.DescribeStation(a, b, station, led);
        Check(report.Contains("Comp. 1 AND") && report.Contains("Switch_A") && report.Contains("LED ="), report);

        var clock = new ManualClock();
        string root = Path.Combine(Path.GetTempPath(), "gatevr-shared-" + Guid.NewGuid().ToString("N"));
        var tracker = new SessionTrackingService(new JsonSessionRepository(root), clock, "DEMO");
        tracker.StartSession();
        tracker.BeginPractice("app-branch-01", "Aplicación Real", 3);
        tracker.Check(true, "correcto");
        Check(tracker.CurrentAttempt != null && !tracker.CurrentAttempt.Passed, "una comprobación no aprueba si faltan tareas");
        tracker.TaskCompleted("wire");
        tracker.TaskCompleted("try");
        tracker.TaskCompleted("check");
        tracker.CompletePractice();
        Check(tracker.CurrentAttempt.Passed, "la práctica queda aprobada al cerrar las tareas");
        Check(CountEvents(tracker.Current, SessionEventType.PracticeCompleted) == 1, "la aprobación no se duplica");
        if (Directory.Exists(root))
            Directory.Delete(root, true);
    }

    private static void TestSessionPersistence()
    {
        Section("Sesión local JSON");
        string root = Path.Combine(Path.GetTempPath(), "gatevr-sessions-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try
        {
            var clock = new ManualClock();
            var repository = new JsonSessionRepository(root);
            var tracker = new SessionTrackingService(repository, clock, "DEMO");
            tracker.StartSession();
            tracker.StartSession();
            tracker.BeginPractice("and-01", "Fundamentos", 3);
            clock.Advance(2500);
            tracker.ConnectionRejected("ciclo");
            tracker.Check(false, "resultado distinto");
            tracker.ResetPractice();
            tracker.TaskCompleted("wire");
            tracker.TaskCompleted("wire");
            tracker.TaskInvalidated("wire");
            tracker.TaskCompleted("wire");
            tracker.Check(true, "correcto");
            tracker.CompletePractice();
            tracker.BeginPractice("or-01", "Fundamentos", 3);
            tracker.ManualSwitch("A");
            tracker.EndSession();

            Check(tracker.LastSaveSucceeded, tracker.LastSaveError);
            Check(tracker.Current.Attempts.Count == 2, "cada práctica conserva su intento");
            PracticeAttemptRecord first = tracker.Current.Attempts[0];
            PracticeAttemptRecord second = tracker.Current.Attempts[1];
            Check(first.PracticeId == "and-01" && first.Passed && first.Closed, "el primer intento queda aprobado");
            Check(Math.Abs(first.DurationSeconds - 2.5d) < 0.001d, "la duración sale del reloj monotónico: " + first.DurationSeconds);
            Check(first.CheckAttempts == 2 && first.FailedChecks == 1 && first.RejectedConnections == 1 && first.Resets == 1, "los contadores no se mezclan");
            Check(first.CompletedTasks == 1 && first.TotalTasks == 3, "la tarea recompletada cuenta una vez");
            Check(second.PracticeId == "or-01" && second.CheckAttempts == 0 && !second.Passed, "el segundo intento empieza limpio");
            Check(CountEvents(tracker.Current, SessionEventType.SessionStarted) == 1, "la sesión no se abre dos veces");
            Check(CountEvents(tracker.Current, SessionEventType.TaskCompleted) == 2, "una tarea repetida sin cambio no duplica el evento");
            Check(CountEvents(tracker.Current, SessionEventType.TaskInvalidated) == 1, "la invalidación queda registrada");
            Check(CountEvents(tracker.Current, SessionEventType.SwitchUsed) == 1, "solo el interruptor manual entra al registro");

            var ids = new HashSet<string>();
            ids.Add(tracker.Current.SessionId);
            bool unique = tracker.Current.SessionId.Length == 32;
            for (int i = 0; i < tracker.Current.Events.Count; i++)
            {
                SessionEvent item = tracker.Current.Events[i];
                unique = unique && ids.Add(item.Id) && item.SessionId == tracker.Current.SessionId;
            }

            Check(unique, "sesión y eventos tienen identificadores distintos");

            SessionRecord loaded;
            string error;
            Check(repository.TryLoad(tracker.Current.SessionId, out loaded, out error), error);
            Check(loaded.SchemaVersion == 1 && loaded.ParticipantCode == "DEMO", "el JSON conserva esquema y código anónimo");
            Check(loaded.Attempts.Count == 2 && loaded.Attempts[0].DurationSeconds == first.DurationSeconds, "la lectura recupera las métricas");
            Check(loaded.Closed && loaded.EndedUtc.Kind == DateTimeKind.Utc, "la sesión cerrada conserva la hora UTC");
            Check(repository.ListSessionIds().Count == 1, "hay un archivo por sesión");

            File.WriteAllText(Path.Combine(root, "rota.json"), "{esto no es json");
            SessionRecord broken;
            Check(!repository.TryLoad("rota", out broken, out error) && broken == null, "un archivo inválido no se interpreta como sesión");
            Check(!repository.TryLoad("no-existe", out broken, out error), "una sesión ausente se informa sin lanzar");

            string blocked = Path.Combine(root, "archivo");
            File.WriteAllText(blocked, "ocupado");
            var failing = new SessionTrackingService(new JsonSessionRepository(Path.Combine(blocked, "Sessions")), clock, "DEMO");
            failing.StartSession();
            Check(!failing.LastSaveSucceeded && failing.Current != null && failing.Current.Events.Count == 1, "un fallo de disco no borra la sesión en memoria");

            PracticeSessionService practice = new PracticeSessionService();
            SwitchNode a = new SwitchNode();
            SwitchNode b = new SwitchNode();
            GateNode and = new GateNode(new AndGate());
            LedNode led = new LedNode();
            and.TryConnectInputA(a);
            and.TryConnectInputB(b);
            led.TryConnect(and);
            int before = tracker.Current.Events.Count;
            practice.ValidateCurrentCircuit(a, b, and, led);
            Check(tracker.Current.Events.Count == before, "el validador no registra los cambios internos de los interruptores");
            Check(CountEvents(tracker.Current, SessionEventType.SwitchUsed) == 1, "sigue habiendo un solo interruptor manual");
        }
        finally
        {
            if (Directory.Exists(root))
                Directory.Delete(root, true);
        }
    }

    private static void TestInventoryEvents()
    {
        Section("Eventos de inventario");
        string root = Path.Combine(Path.GetTempPath(), "gatevr-inventory-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try
        {
            var repository = new JsonSessionRepository(root);
            var tracker = new SessionTrackingService(repository, new ManualClock(), "DEMO");
            tracker.StartSession();
            tracker.BeginPractice("and-01", "Fundamentos", 3);
            tracker.Record(SessionEventType.GateGrabbed, "AND");
            tracker.Record(SessionEventType.GateReleased, "AND");
            tracker.Record(SessionEventType.GateSnapped, "AND -> Comp. 1");
            tracker.ChangeGate("AND");

            Check(CountEvents(tracker.Current, SessionEventType.GateGrabbed) == 1, "un agarre genera un solo evento");
            Check(CountEvents(tracker.Current, SessionEventType.GateReleased) == 1, "una liberación genera un solo evento");
            Check(CountEvents(tracker.Current, SessionEventType.GateSnapped) == 1, "un acoplamiento genera un solo evento");
            Check(CountEvents(tracker.Current, SessionEventType.GateChanged) == 1, "la sustitución genera un solo evento");
            Check(CountEvents(tracker.Current, SessionEventType.Teleported) == 0, "la sesión nueva no registra teletransporte");

            SessionRecord loaded;
            string error;
            Check(repository.TryLoad(tracker.Current.SessionId, out loaded, out error), error);
            Check(CountEvents(loaded, SessionEventType.GateReleased) == 1, "el JSON conserva la liberación");
            Check(loaded.Attempts[0].Passed == false, "agarrar una pieza no aprueba la práctica");
        }
        finally
        {
            if (Directory.Exists(root))
                Directory.Delete(root, true);
        }
    }

    private static void TestOrientationMetrics()
    {
        Section("La orientación no abre ni contamina una práctica");
        string root = Path.Combine(Path.GetTempPath(), "gatevr-orientation-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try
        {
            var repository = new JsonSessionRepository(root);
            var tracker = new SessionTrackingService(repository, new ManualClock(), "DEMO");
            tracker.StartSession();
            tracker.CloseOpenAttempt();
            tracker.Record(SessionEventType.SwitchUsed, "A");
            tracker.Record(SessionEventType.ConnectionMade, "ensayo");
            tracker.Record(SessionEventType.GateGrabbed, "AND");
            Check(tracker.Current.Attempts.Count == 0, "la orientación inicial no crea un intento");
            Check(CountEvents(tracker.Current, SessionEventType.SwitchUsed) == 0, "el interruptor del ensayo no queda registrado");
            Check(CountEvents(tracker.Current, SessionEventType.ConnectionMade) == 0, "el cable del ensayo no queda registrado");
            Check(CountEvents(tracker.Current, SessionEventType.GateGrabbed) == 0, "el agarre del ensayo no queda registrado");

            tracker.BeginPractice("and-01", "Fundamentos", 3);
            tracker.ManualSwitch("A");
            tracker.CloseOpenAttempt();
            PracticeAttemptRecord closed = tracker.Current.Attempts[0];
            Check(closed.Closed && !closed.Passed && closed.CheckAttempts == 0, "repetir la orientación cierra el intento sin aprobarlo");
            int switchesBefore = CountEvents(tracker.Current, SessionEventType.SwitchUsed);
            tracker.Record(SessionEventType.SwitchUsed, "A");
            tracker.Record(SessionEventType.ConnectionMade, "ensayo");
            Check(CountEvents(tracker.Current, SessionEventType.SwitchUsed) == switchesBefore, "el segundo ensayo no añade interruptores");
            Check(CountEvents(tracker.Current, SessionEventType.ConnectionMade) == 0, "el segundo ensayo no añade cables");

            tracker.BeginPractice("and-01", "Fundamentos", 3);
            PracticeAttemptRecord fresh = tracker.Current.Attempts[1];
            Check(fresh.PracticeId == "and-01" && !fresh.Passed && fresh.CheckAttempts == 0, "Fundamentos empieza en un intento limpio");
            Check(tracker.CurrentAttempt == fresh, "el intento vigente es el de Fundamentos");
        }
        finally
        {
            if (Directory.Exists(root))
                Directory.Delete(root, true);
        }
    }

    private static int CountEvents(SessionRecord session, SessionEventType type)
    {
        int count = 0;
        for (int i = 0; i < session.Events.Count; i++)
        {
            if (session.Events[i].Type == type)
                count++;
        }

        return count;
    }

    private sealed class ManualClock : IClock
    {
        public DateTime UtcNow = new DateTime(2026, 11, 28, 18, 0, 0, DateTimeKind.Utc);

        public long MonotonicMilliseconds;

        DateTime IClock.UtcNow
        {
            get { return UtcNow; }
        }

        long IClock.MonotonicMilliseconds
        {
            get { return MonotonicMilliseconds; }
        }

        public void Advance(long milliseconds)
        {
            MonotonicMilliseconds += milliseconds;
            UtcNow = UtcNow.AddMilliseconds(milliseconds);
        }
    }

    private sealed class ProbeGate : ILogicGate
    {
        public int Calls;

        public string Name
        {
            get { return "PROBE"; }
        }

        public bool Evaluate(bool[] inputs)
        {
            Calls++;
            return inputs != null && inputs.Length == 2 && inputs[0] && inputs[1];
        }
    }

    private sealed class NameOnlyNotGate : ILogicGate
    {
        public string Name
        {
            get { return "NOT"; }
        }

        public bool Evaluate(bool[] inputs)
        {
            return inputs != null && inputs.Length > 0 && !inputs[0];
        }
    }
}
