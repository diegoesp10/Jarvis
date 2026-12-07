using System.Windows.Threading;
using Jarvis.Core.Audio;
using Jarvis.Core.Conversation;
using Jarvis.Core.Pipeline;

namespace Jarvis.Hud.ViewModels;

public sealed class MainViewModel : ObservableObject, IDisposable
{
    private const string LoadingStatus = "Cargando modelos…";

    private static readonly TimeSpan LevelRefreshInterval = TimeSpan.FromMilliseconds(33);

    private readonly AssistantActivity activity;
    private readonly Dispatcher dispatcher;
    private readonly DispatcherTimer levelTimer;
    private float inputLevel;
    private float outputLevel;
    private AssistantState state;
    private ConversationTone tone;
    private bool started;
    private string statusText = LoadingStatus;
    private string userText = string.Empty;
    private string assistantText = string.Empty;
    private double level;
    private bool hasError;
    private string? problem;

    public MainViewModel(AssistantActivity activity, Dispatcher dispatcher)
    {
        this.activity = activity;
        this.dispatcher = dispatcher;
        levelTimer = new DispatcherTimer(LevelRefreshInterval, DispatcherPriority.Render, OnLevelTick, dispatcher);

        activity.StateChanged += OnStateChanged;
        activity.ToneChanged += OnToneChanged;
        activity.TranscriptAdded += OnTranscriptAdded;
        activity.LevelChanged += OnLevelChanged;
        activity.ProblemReported += OnProblemReported;
    }

    public AssistantState State
    {
        get => state;
        private set => SetProperty(ref state, value);
    }

    public ConversationTone Tone
    {
        get => tone;
        private set => SetProperty(ref tone, value);
    }

    public string StatusText
    {
        get => statusText;
        private set => SetProperty(ref statusText, value);
    }

    public string UserText
    {
        get => userText;
        private set => SetProperty(ref userText, value);
    }

    public string AssistantText
    {
        get => assistantText;
        private set => SetProperty(ref assistantText, value);
    }

    public double Level
    {
        get => level;
        private set => SetProperty(ref level, value);
    }

    public bool HasError
    {
        get => hasError;
        private set => SetProperty(ref hasError, value);
    }

    public void ReportStartupFailure(Exception exception) => dispatcher.BeginInvoke(() =>
    {
        HasError = true;
        StatusText = $"No he podido arrancar: {exception.GetBaseException().Message}";
    });

    public void Dispose()
    {
        activity.StateChanged -= OnStateChanged;
        activity.ToneChanged -= OnToneChanged;
        activity.TranscriptAdded -= OnTranscriptAdded;
        activity.LevelChanged -= OnLevelChanged;
        activity.ProblemReported -= OnProblemReported;
        levelTimer.Stop();
    }

    private void OnStateChanged(object? sender, AssistantState newState) => dispatcher.BeginInvoke(() =>
    {
        started = true;
        State = newState;
        RefreshStatus();
    });

    private void OnToneChanged(object? sender, ConversationTone newTone) => dispatcher.BeginInvoke(() =>
    {
        Tone = newTone;
        RefreshStatus();
    });

    private void OnProblemReported(object? sender, string message) => dispatcher.BeginInvoke(() =>
    {
        started = true;
        problem = message;
        RefreshStatus();
    });

    private void RefreshStatus()
    {
        if (started && !HasError)
            StatusText = problem ?? Describe(State, Tone);
    }

    private void OnTranscriptAdded(object? sender, TranscriptLine line) => dispatcher.BeginInvoke(() =>
    {
        if (line.Speaker == Speaker.User)
        {
            problem = null;
            UserText = line.Text;
            AssistantText = string.Empty;
            RefreshStatus();
        }
        else
        {
            AssistantText = line.Text;
        }
    });

    private void OnLevelChanged(object? sender, AudioLevel audioLevel)
    {
        if (audioLevel.Direction == AudioDirection.Input)
            Volatile.Write(ref inputLevel, audioLevel.Value);
        else
            Volatile.Write(ref outputLevel, audioLevel.Value);
    }

    private void OnLevelTick(object? sender, EventArgs e) =>
        Level = Math.Max(Volatile.Read(ref inputLevel), Volatile.Read(ref outputLevel));

    private static string Describe(AssistantState state, ConversationTone tone) => (state, tone) switch
    {
        (AssistantState.Speaking or AssistantState.Listening, ConversationTone.Alert) => "Alerta",
        (AssistantState.WaitingForWakeWord, _) => "Di «Jarvis»",
        (AssistantState.Listening, _) => "Escuchando",
        (AssistantState.Thinking, _) => "Pensando",
        (AssistantState.Speaking, _) => "Respondiendo",
        _ => "En pausa",
    };
}
