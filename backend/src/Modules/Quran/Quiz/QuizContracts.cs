using DeenCompanion.Domain.Quran;

namespace DeenCompanion.Modules.Quran.Quiz;

/// <summary>
/// Start a quiz either for a task (its assigned ayahs are used) or for an
/// exact range chosen in the reader (1–10 ayahs of one surah).
/// </summary>
/// <param name="Language">Translation language for options; default = the user's language (English for Arabic UI).</param>
public sealed record CreateQuizRequest(Guid? DailyTaskId, int? Surah, int? FromAyah, int? ToAyah, string? Language);

public sealed record SubmittedAnswerDto(Guid QuestionId, Guid? OptionId, string? Text);

/// <param name="SelfReportedReading">The user's own statement that they read the ayahs (optional, stored separately).</param>
public sealed record SubmitQuizRequest(IReadOnlyList<SubmittedAnswerDto> Answers, bool? SelfReportedReading);

public sealed record SelfAssessmentRequest(SelfAssessment Assessment);

/// <param name="Reference">Shown only after submission (it would reveal the answer).</param>
/// <param name="IsCorrect">Shown only after submission.</param>
public sealed record QuizOptionDto(Guid Id, string Text, string? Reference, bool? IsCorrect);

public sealed record QuizAyahDto(int Surah, int Ayah, string Reference, string Text);

/// <param name="IsCorrect">Choice questions only; written answers are never auto-scored (null).</param>
public sealed record QuizAnswerDto(Guid? SelectedOptionId, string? Text, bool? IsCorrect, SelfAssessment? SelfAssessment);

/// <summary>One ayah as the explanation shows it: verbatim Arabic, approved translation and the translator's own notes.</summary>
public sealed record ExplanationAyahDto(string Reference, string Arabic, string Translation, string? Footnotes);

/// <summary>
/// Shown after submission. Never written by the app or an AI:
/// "source" = the approved translation of the relevant ayahs with the
/// translator's footnotes (verbatim); "reviewed" = a qualified reviewer's
/// explanation (bank questions), with the reviewer's name.
/// </summary>
/// <param name="ChosenReference">For a wrong choice: the ayah whose text the user picked.</param>
public sealed record QuizExplanationDto(
    string Kind,
    IReadOnlyList<ExplanationAyahDto> Ayahs,
    string? ChosenReference,
    string? ReviewedText,
    string? ReviewedBy,
    string Attribution);

/// <param name="PromptKey">Source-derived questions: fixed prompt the app shows in the UI language.</param>
/// <param name="PromptText">Reviewed bank questions: the reviewed prompt.</param>
/// <param name="ShownAyahs">Arabic ayahs (verbatim) shown with the question.</param>
/// <param name="OptionKind">"translation" (approved translation text), "quran" (Arabic ayah text) or "text" (reviewed bank text).</param>
/// <param name="ReferenceAnswer">Short answers: the approved translation to compare with — only after submission.</param>
/// <param name="Explanation">Only after submission.</param>
public sealed record QuizQuestionDto(
    Guid Id,
    int Position,
    QuizQuestionType Type,
    QuizQuestionProvenance Provenance,
    string Reference,
    string? PromptKey,
    string? PromptText,
    IReadOnlyList<QuizAyahDto> ShownAyahs,
    string OptionKind,
    string Language,
    bool Scored,
    IReadOnlyList<QuizOptionDto> Options,
    QuizAnswerDto? Answer,
    string? ReferenceAnswer,
    QuizExplanationDto? Explanation);

/// <param name="Correct">Correct choice answers.</param>
/// <param name="Scored">Choice questions (written answers are not part of the score).</param>
/// <param name="Written">Written answers (short answer / reflection), not scored.</param>
public sealed record QuizScoreDto(int Correct, int Scored, int Written, int ScoringVersion);

/// <param name="Completed">Whether the linked task is now completed by this quiz.</param>
/// <param name="ReadingRecorded">Whether the app recorded these ayahs on screen that day (activity, not proof).</param>
public sealed record QuizTaskLinkDto(Guid TaskId, bool Completed, bool? ReadingRecorded);

/// <param name="Disclaimer">The quiz result is not proof of attentive reading (plan Phase 7).</param>
public sealed record QuizDto(
    Guid Id,
    int Surah,
    int FromAyah,
    int ToAyah,
    string Reference,
    string Language,
    QuizAttemptStatus Status,
    IReadOnlyList<QuizQuestionDto> Questions,
    QuizScoreDto? Score,
    bool? SelfReportedReading,
    QuizTaskLinkDto? Task,
    ContentSourceDto Text,
    ContentSourceDto Translation,
    int GeneratorVersion,
    string Disclaimer,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset? SubmittedAtUtc);

public sealed record QuizSummaryDto(
    Guid Id, string Reference, int Surah, int FromAyah, int ToAyah, QuizAttemptStatus Status, int? Correct, int? Scored,
    Guid? DailyTaskId, DateTimeOffset CreatedAtUtc, DateTimeOffset? SubmittedAtUtc);
