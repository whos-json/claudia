using System;
using System.Diagnostics;
using System.Threading;
using System.Windows.Automation;

partial class Switcher
{
    // Restrict actions to Claude's own windows and native menu items.
    static AutomationElement FindControl(int pid, ControlType type, string name, int attempts)
    {
        var match = new AndCondition(new PropertyCondition(AutomationElement.ControlTypeProperty, type), new PropertyCondition(AutomationElement.NameProperty, name));
        var process = new PropertyCondition(AutomationElement.ProcessIdProperty, pid);
        for (int i = 0; i < attempts; i++)
        {
            foreach (AutomationElement window in AutomationElement.RootElement.FindAll(TreeScope.Children, process))
            {
                var element = window.FindFirst(TreeScope.Descendants, match);
                if (element != null && !element.Current.IsOffscreen && element.Current.IsEnabled)
                    return element;
            }

            Thread.Sleep(180);
        }

        return null;
    }

    static bool InvokeItem(AutomationElement item)
    {
        if (item == null)
        {
            return false;
        }

        object pattern;
        if (item.TryGetCurrentPattern(ExpandCollapsePattern.Pattern, out pattern) && ((ExpandCollapsePattern)pattern).Current.ExpandCollapseState != ExpandCollapseState.LeafNode)
        {
            ((ExpandCollapsePattern)pattern).Expand();
            return true;
        }

        if (item.TryGetCurrentPattern(InvokePattern.Pattern, out pattern))
        {
            ((InvokePattern)pattern).Invoke();
            return true;
        }

        return false;
    }

    static void ExitDesktop(int pid)
    {
        try
        {
            var exit = FindControl(pid, ControlType.MenuItem, "Exit", 1);
            if (exit == null)
            {
                var fileItem = FindControl(pid, ControlType.MenuItem, "File", 1);
                if (fileItem == null)
                {
                    if (!InvokeItem(FindControl(pid, ControlType.Button, "Menu", 6)))
                        return;
                    fileItem = FindControl(pid, ControlType.MenuItem, "File", 6);
                }

                if (!InvokeItem(fileItem))
                    return;
                exit = FindControl(pid, ControlType.MenuItem, "Exit", 6);
            }

            if (exit != null && FindControl(pid, ControlType.MenuItem, "File", 1) != null)
                InvokeItem(exit);
        }
        catch (ElementNotAvailableException)
        {
        }
        catch (InvalidOperationException)
        {
        }
        catch (System.Runtime.InteropServices.COMException)
        {
        }
    }
}
