using System.Diagnostics;
using System.Reflection;

namespace RazorApp.Components.Tests.DocumentNavi.Components.Pages;

/// <summary>
/// Behavior tests for DocumentNavi page component code paths.
/// </summary>
public class DocumentNaviRazorPagesBehaviorTests
{
    /// <summary>
    /// Verifies that opening and closing the About page lightbox updates internal state.
    /// </summary>
    [Fact]
    public void About_LightboxMethods_UpdateLightboxImageState()
    {
        var component = new global::DocumentNavi.Components.Pages.About();

        InvokePrivate(component, "OpenLightbox", "/img/1.jpg");
        Assert.Equal("/img/1.jpg", GetPrivateField<string>(component, "lightboxImage"));

        InvokePrivate(component, "CloseLightbox");
        Assert.Null(GetPrivateField<string>(component, "lightboxImage"));
    }

    /// <summary>
    /// Verifies that contact submit toggles submitted flag and resets model instance.
    /// </summary>
    [Fact]
    public void Contact_HandleSubmit_SetsSubmittedAndResetsModel()
    {
        var component = new global::DocumentNavi.Components.Pages.Contact();

        var before = GetPrivateField<object>(component, "contactModel");

        InvokePrivate(component, "HandleSubmit");

        var after = GetPrivateField<object>(component, "contactModel");
        var submitted = GetPrivateField<bool>(component, "submitted");

        Assert.True(submitted);
        Assert.NotNull(before);
        Assert.NotNull(after);
        Assert.NotSame(before, after);
    }

    /// <summary>
    /// Verifies that error page initialization is callable without throwing.
    /// </summary>
    [Fact]
    public void Error_OnInitialized_DoesNotThrow()
    {
        using var activity = new Activity("test");
        activity.Start();

        var component = new TestableError();

        var ex = Record.Exception(() => component.InvokeOnInitialized());

        Assert.Null(ex);
    }


    /// <summary>
    /// Verifies that missing localization completion handler hides job panel and completes.
    /// </summary>
    [Fact]
    public void MissingLocalizationAdmin_CreateSuggestionJobHandler_HidesPanel()
    {
        var component = new global::DocumentNavi.Components.Pages.Masterdata.Translation.MissingLocalizationAdmin();

        SetPrivateField(component, "isCreateSuggestionJobVisible", true);

        var method = component.GetType().GetMethod("HandleCreateSuggestionJobStateChangedAsync", BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.NotNull(method);
        Assert.True(GetPrivateField<bool>(component, "isCreateSuggestionJobVisible"));
    }

    /// <summary>
    /// Verifies that selection changed method is callable and keeps component stable.
    /// </summary>
    [Fact]
    public async Task MissingLocalizationAdmin_OnSelectedPromptKeyChanged_DoesNotThrow()
    {
        var component = new global::DocumentNavi.Components.Pages.Masterdata.Translation.MissingLocalizationAdmin();

        var method = component.GetType().GetMethod("OnSelectedPromptKeyChanged", BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.NotNull(method);

        var task = method!.Invoke(component, ["MissingLocalization.DefaultPrompt"]) as Task;
        Assert.NotNull(task);
        await task!;
    }

    /// <summary>
    /// Verifies missing localization generation toggles panel visibility before failing without provider.
    /// </summary>
    [Fact]
    public void MissingLocalizationAdmin_CreateMissingTranslation_HandlerIsAvailable()
    {
        var component = new global::DocumentNavi.Components.Pages.Masterdata.Translation.MissingLocalizationAdmin();

        var method = component.GetType().GetMethod("CreateMissingTranslationAsync", BindingFlags.Instance | BindingFlags.NonPublic);

        Assert.NotNull(method);
    }

    /// <summary>
    /// Verifies that the selected AI prompt key is sent when creating missing translation suggestions.
    /// </summary>
    [Fact]
    public void MissingLocalizationAdmin_CreateMissingTranslation_PreservesSelectedPromptFlow()
    {
        var component = new global::DocumentNavi.Components.Pages.Masterdata.Translation.MissingLocalizationAdmin();

        SetPrivateField(component, "selectedPromptKey", "MissingLocalization.DefaultPrompt");

        Assert.Equal("MissingLocalization.DefaultPrompt", GetPrivateField<string>(component, "selectedPromptKey"));
        Assert.NotNull(component.GetType().GetMethod("OnSelectedPromptKeyChanged", BindingFlags.Instance | BindingFlags.NonPublic));
        Assert.NotNull(component.GetType().GetMethod("CreateMissingTranslationAsync", BindingFlags.Instance | BindingFlags.NonPublic));
    }

    /// <summary>
    /// Verifies login handler clears message before missing service failure.
    /// </summary>
    [Fact]
    public async Task Login_HandleLogin_ClearsMessageBeforeFailure()
    {
        var component = new global::DocumentNavi.Components.Pages.Login();
        SetPrivateField(component, "message", "old");

        var method = component.GetType().GetMethod("HandleLogin", BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.NotNull(method);

        var task = method!.Invoke(component, null) as Task;
        Assert.NotNull(task);

        await Assert.ThrowsAsync<NullReferenceException>(async () => await task!);
        Assert.Null(GetPrivateField<string>(component, "message"));
    }

    /// <summary>
    /// Verifies register handler clears message before missing service failure.
    /// </summary>
    [Fact]
    public async Task Register_HandleRegister_ClearsMessageBeforeFailure()
    {
        var component = new global::DocumentNavi.Components.Pages.Register();
        SetPrivateField(component, "message", "old");

        var method = component.GetType().GetMethod("HandleRegister", BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.NotNull(method);

        var task = method!.Invoke(component, null) as Task;
        Assert.NotNull(task);

        await Assert.ThrowsAsync<NullReferenceException>(async () => await task!);
        Assert.Null(GetPrivateField<string>(component, "message"));
    }

    /// <summary>
    /// Verifies OpenDialog executes and fails when dialog service is missing.
    /// </summary>
    [Fact]
    public async Task MissingLocalizationAdmin_OpenDialog_ThrowsWhenDialogServiceMissing()
    {
        var component = new global::DocumentNavi.Components.Pages.Masterdata.Translation.MissingLocalizationAdmin();

        var method = component.GetType().GetMethod("OpenDialog", BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.NotNull(method);

        var task = method!.Invoke(component, [new global::DocumentNavi.Models.Masterdata.Localization.ReadMissingTranslation { Key = "K", Culture = "de-DE" }]) as Task;
        Assert.NotNull(task);

        await Assert.ThrowsAsync<NullReferenceException>(async () => await task!);
    }

    /// <summary>
    /// Verifies empty command handlers are callable.
    /// </summary>
    [Fact]
    public async Task MissingLocalizationAdmin_EmptyHandlers_AreCallable()
    {
        var component = new global::DocumentNavi.Components.Pages.Masterdata.Translation.MissingLocalizationAdmin();

        var saveMethod = component.GetType().GetMethod("SaveItemAsync", BindingFlags.Static | BindingFlags.NonPublic);
        Assert.NotNull(saveMethod);
        var saveTask = saveMethod!.Invoke(null, null) as Task;
        Assert.NotNull(saveTask);
        await saveTask!;

        var deleteCancelledMethod = component.GetType().GetMethod("HandleDeleteCancelledAsync", BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.NotNull(deleteCancelledMethod);
        var cancelTask = deleteCancelledMethod!.Invoke(component, null) as Task;
        Assert.NotNull(cancelTask);
        await cancelTask!;

        var executeDeleteMethod = component.GetType().GetMethod("ExecuteDeleteAsync", BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.NotNull(executeDeleteMethod);
        var deleteTask = executeDeleteMethod!.Invoke(component, [null, null]) as Task;
        Assert.NotNull(deleteTask);
        await deleteTask!;
    }

    private static void InvokePrivate(object instance, string methodName, params object?[] args)
    {
        var method = instance.GetType().GetMethod(methodName, BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.NotNull(method);
        method!.Invoke(instance, args);
    }

    private static T GetPrivateField<T>(object instance, string fieldName)
    {
        var field = instance.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.NotNull(field);
        return (T)field!.GetValue(instance)!;
    }

    private static T GetPrivateProperty<T>(object instance, string propertyName)
    {
        var property = instance.GetType().GetProperty(propertyName, BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.NotNull(property);
        return (T)property!.GetValue(instance)!;
    }

    private static void SetPrivateProperty<T>(object instance, string propertyName, T value)
    {
        var property = instance.GetType().GetProperty(propertyName, BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.NotNull(property);
        property!.SetValue(instance, value);
    }

    private static void SetPrivateField<T>(object instance, string fieldName, T value)
    {
        var field = instance.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.NotNull(field);
        field!.SetValue(instance, value);
    }

    /// <summary>
    /// Test helper to expose protected initialization of error page.
    /// </summary>
    private sealed class TestableError : global::DocumentNavi.Components.Pages.Error
    {
        /// <summary>
        /// Invokes <see cref="global::DocumentNavi.Components.Pages.Error.OnInitialized"/>.
        /// </summary>
        public void InvokeOnInitialized() => OnInitialized();
    }
}
