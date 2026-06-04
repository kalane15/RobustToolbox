using System;
//SW cutscene start
using Robust.Client.UserInterface;
//SW cutscene end
using Robust.Shared.IoC;

namespace Robust.Client.WebViewHook
{
    /// <summary>
    /// Used so that the IWebViewManager can be loaded when loading Robust.Client.WebView.
    /// </summary>
    [AttributeUsage(AttributeTargets.Assembly)]
    internal sealed class WebViewManagerImplAttribute : Attribute
    {
        public readonly Type ImplementationType;

        public WebViewManagerImplAttribute(Type implementationType)
        {
            ImplementationType = implementationType;
        }
    }

    internal interface IWebViewManagerHook
    {
        void PreInitialize(IDependencyCollection dependencies, GameController.DisplayMode mode);
        void Initialize();
        void Update();
        void Shutdown();
    }

    //SW cutscene start
    public interface IWebViewControlFactory
    {
        Control CreateWebViewControl(string url, bool alwaysActive, Func<string, bool>? beforeBrowse = null);
    }
    //SW cutscene end
}
