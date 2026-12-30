using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Wpf.Ui.Controls;

namespace CoreLogger.UI
{
    public class TreeViewItemModel
    {
        public string Header { get; set; }

        public SymbolRegular Icon { get; set; }

        public object Tag { get; set; }

        public ObservableCollection<TreeViewItemModel> Children { get; } = new ObservableCollection<TreeViewItemModel>();
    }
}
