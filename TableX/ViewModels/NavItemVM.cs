using System;

namespace TableX.ViewModels
{
    // Una pestaña de la NavBar
    public class NavItemVM
    {
        public NavItemVM(string title, string icon, Func<object> createPage)
        {
            Title = title;
            Icon = icon;
            CreatePage = createPage;
        }

        public string Title { get; }

        public string Icon { get; }

        public Func<object> CreatePage { get; }
    }
}
