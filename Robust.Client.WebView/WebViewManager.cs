using System.Diagnostics.CodeAnalysis;
//SW cutscene start
using System;
//SW cutscene end
using Robust.Client.WebView;
using Robust.Client.WebView.Cef;
using Robust.Client.WebView.Headless;
using Robust.Client.WebViewHook;
//SW cutscene start
using Robust.Client.UserInterface;
//SW cutscene end
using Robust.Shared.Configuration;
using Robust.Shared.IoC;
using Robust.Shared.Reflection;
using Robust.Shared.Utility;

[assembly: WebViewManagerImpl(typeof(WebViewManager))]

namespace Robust.Client.WebView
{
    //SW cutscene start
    internal sealed class WebViewManager : IWebViewManagerInternal, IWebViewManagerHook, IWebViewControlFactory
    //SW cutscene end
    {
        private IWebViewManagerImpl? _impl;

        public void PreInitialize(IDependencyCollection dependencies, GameController.DisplayMode mode)
        {
            DebugTools.Assert(_impl == null, "WebViewManager has already been initialized!");

            var cfg = dependencies.Resolve<IConfigurationManagerInternal>();
            cfg.LoadCVarsFromAssembly(typeof(WebViewManager).Assembly);

            var refl = dependencies.Resolve<IReflectionManager>();
            refl.LoadAssemblies(typeof(WebViewManager).Assembly);

            dependencies.RegisterInstance<IWebViewManager>(this);
            dependencies.RegisterInstance<IWebViewManagerInternal>(this);
            //SW cutscene start
            dependencies.RegisterInstance<IWebViewControlFactory>(this);
            //SW cutscene end

            if (mode == GameController.DisplayMode.Headless || cfg.GetCVar(WCVars.WebHeadless))
                _impl = new WebViewManagerHeadless();
            else
                _impl = new WebViewManagerCef();

            dependencies.InjectDependencies(_impl, oneOff: true);
        }

        public void Initialize()
        {
            DebugTools.Assert(_impl != null, "WebViewManager has not yet been initialized!");

            _impl!.Initialize();
        }

        public void Update()
        {
            DebugTools.Assert(_impl != null, "WebViewManager has not yet been initialized!");

            _impl!.Update();
        }

        public void Shutdown()
        {
            DebugTools.Assert(_impl != null, "WebViewManager has not yet been initialized!");

            _impl!.Shutdown();
        }

        public IWebViewWindow CreateBrowserWindow(BrowserWindowCreateParameters createParams)
        {
            DebugTools.Assert(_impl != null, "WebViewManager has not yet been initialized!");

            return _impl!.CreateBrowserWindow(createParams);
        }

        public void SetResourceMimeType(string extension, string mimeType)
        {
            DebugTools.Assert(_impl != null, "WebViewManager has not yet been initialized!");

            _impl!.SetResourceMimeType(extension, mimeType);
        }

        public bool TryGetResourceMimeType(string extension, [NotNullWhen(true)] out string? mimeType)
        {
            DebugTools.Assert(_impl != null, "WebViewManager has not yet been initialized!");

            return _impl!.TryGetResourceMimeType(extension, out mimeType);
        }

        public IWebViewControlImpl MakeControlImpl(WebViewControl owner)
        {
            DebugTools.Assert(_impl != null, "WebViewManager has not yet been initialized!");

            return _impl!.MakeControlImpl(owner);
        }

        //SW cutscene start
        public Control CreateWebViewControl(string url, bool alwaysActive, Func<string, bool>? beforeBrowse = null)
        {
            var control = new WebViewControl
            {
                Url = url,
                AlwaysActive = alwaysActive,
            };

            if (beforeBrowse != null)
            {
                control.AddBeforeBrowseHandler(context =>
                {
                    if (beforeBrowse(context.Url))
                        context.DoCancel();
                });
            }

            return control;
        }
        //SW cutscene end
    }
}
