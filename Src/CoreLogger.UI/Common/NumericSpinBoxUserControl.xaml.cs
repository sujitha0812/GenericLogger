using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;

namespace CoreLogger.UI
{
    /// <summary>
    /// Interaction logic for NumericSpinBoxUserControl.xaml
    /// </summary>
    [System.Reflection.Obfuscation(Exclude = true, ApplyToMembers = true)]
    public partial class NumericSpinBoxUserControl : UserControl
    {
        public NumericSpinBoxUserControl()
        {
            InitializeComponent();
        }
        private string LastText;

        #region Dependency Properties

        public byte ParentID
        {
            get { return (byte)GetValue(ParentIDProperty); }
            set { SetValue(ParentIDProperty, value); }
        }

        public static readonly DependencyProperty ParentIDProperty =
            DependencyProperty.Register("ParentID", typeof(byte), typeof(NumericSpinBoxUserControl), new FrameworkPropertyMetadata(default(byte), FrameworkPropertyMetadataOptions.BindsTwoWayByDefault));

        public byte ID
        {
            get { return (byte)GetValue(IDProperty); }
            set { SetValue(IDProperty, value); }
        }

        public static readonly DependencyProperty IDProperty =
            DependencyProperty.Register("ID", typeof(byte), typeof(NumericSpinBoxUserControl), new FrameworkPropertyMetadata(default(byte), FrameworkPropertyMetadataOptions.BindsTwoWayByDefault));


        public double IncrementValue
        {
            get { return (double)GetValue(IncrementValueProperty); }
            set { SetValue(IncrementValueProperty, value); }
        }

        public static readonly DependencyProperty IncrementValueProperty =
            DependencyProperty.Register("IncrementValue", typeof(double), typeof(NumericSpinBoxUserControl), new FrameworkPropertyMetadata(1d, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault));

        public double DefaultValue
        {
            get { return (double)GetValue(DefaultValueProperty); }
            set { SetValue(DefaultValueProperty, value); }
        }

        public static readonly DependencyProperty DefaultValueProperty =
            DependencyProperty.Register("DefaultValue", typeof(double), typeof(NumericSpinBoxUserControl), new FrameworkPropertyMetadata(default(double), FrameworkPropertyMetadataOptions.BindsTwoWayByDefault));


        public double MaxValue
        {
            get { return (double)GetValue(MaxValueProperty); }
            set { SetValue(MaxValueProperty, value); }
        }

        public static readonly DependencyProperty MaxValueProperty =
            DependencyProperty.Register("MaxValue", typeof(double), typeof(NumericSpinBoxUserControl), new FrameworkPropertyMetadata(default(double), FrameworkPropertyMetadataOptions.BindsTwoWayByDefault));


        public double MinValue
        {
            get { return (double)GetValue(MinValueProperty); }
            set { SetValue(MinValueProperty, value); }
        }

        public static readonly DependencyProperty MinValueProperty =
            DependencyProperty.Register("MinValue", typeof(double), typeof(NumericSpinBoxUserControl), new FrameworkPropertyMetadata(default(double), FrameworkPropertyMetadataOptions.BindsTwoWayByDefault));


        public string HeaderName
        {
            get { return (string)GetValue(HeaderNameProperty); }
            set { SetValue(HeaderNameProperty, value); }
        }

        public static readonly DependencyProperty HeaderNameProperty =
            DependencyProperty.Register("HeaderName", typeof(string), typeof(NumericSpinBoxUserControl), new FrameworkPropertyMetadata(default(string), FrameworkPropertyMetadataOptions.BindsTwoWayByDefault));


        public string SettingsToolTip
        {
            get { return (string)GetValue(SettingsToolTipProperty); }
            set { SetValue(SettingsToolTipProperty, value); }
        }

        public static readonly DependencyProperty SettingsToolTipProperty =
            DependencyProperty.Register("SettingsToolTip", typeof(string), typeof(NumericSpinBoxUserControl), new FrameworkPropertyMetadata(default(string), FrameworkPropertyMetadataOptions.BindsTwoWayByDefault));

        public bool IsTransparentBackground
        {
            get => (bool)GetValue(IsTransparentBackgroundProperty);
            set => SetValue(IsTransparentBackgroundProperty, value);
        }

        public static readonly DependencyProperty IsTransparentBackgroundProperty =
            DependencyProperty.Register(nameof(IsTransparentBackground), typeof(bool), typeof(NumericSpinBoxUserControl), new PropertyMetadata(false));

        public bool IsVerticalLayout
        {
            get => (bool)GetValue(IsVerticalLayoutProperty);
            set => SetValue(IsVerticalLayoutProperty, value);
        }

        public static readonly DependencyProperty IsVerticalLayoutProperty = 
            DependencyProperty.Register(nameof(IsVerticalLayout), typeof(bool), typeof(NumericSpinBoxUserControl),new PropertyMetadata(true, OnIsVerticalLayoutChanged));

        private static void OnIsVerticalLayoutChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is NumericSpinBoxUserControl control)
                control.UpdateLayoutOrientation();
        }

        private void UpdateLayoutOrientation()
        {
            if (x_NumericLayoutRoot == null)
                return;

            x_NumericLayoutRoot.RowDefinitions.Clear();
            x_NumericLayoutRoot.ColumnDefinitions.Clear();

            if (IsVerticalLayout)
            {
                x_NumericLayoutRoot.RowDefinitions.Add(new RowDefinition());
                x_NumericLayoutRoot.RowDefinitions.Add(new RowDefinition());
                Grid.SetRow(x_ChildHeader, 0);
                Grid.SetRow(x_ValuePanel, 1);
            }
            else
            {
                x_NumericLayoutRoot.ColumnDefinitions.Add(new ColumnDefinition() { Width = new GridLength(1, GridUnitType.Star) });
                x_NumericLayoutRoot.ColumnDefinitions.Add(new ColumnDefinition() { Width = new GridLength(3, GridUnitType.Star) });
                Grid.SetColumn(x_ChildHeader, 0);
                Grid.SetColumn(x_ValuePanel, 1);
            }
        }   
        #endregion

        #region Events

        public event EventHandler<string> ValueChanged;

        private void OnIncrement_Click(object sender, RoutedEventArgs e)
        {
            if (double.TryParse(x_ValueBox.Text, out double currentValue))
            {
                double newValue = currentValue + IncrementValue;
                if (newValue > MaxValue)
                {
                    newValue = MaxValue;
                }
                DefaultValue = newValue;

                ValueChanged?.Invoke(this, x_ChildHeader.Content?.ToString());
            }
        }

        private void OnDecrement_Click(object sender, RoutedEventArgs e)
        {
            if (double.TryParse(x_ValueBox.Text, out double currentValue))
            {
                double newValue = currentValue - IncrementValue;
                if (newValue < MinValue)
                {
                    newValue = MinValue;
                }
                DefaultValue = newValue;
                ValueChanged?.Invoke(this, x_ChildHeader.Content?.ToString());
            }
        }

        private void x_ValueBox_PreviewTextInput(object sender, TextCompositionEventArgs e)
        {
            TextBox textBox = sender as TextBox;
            Regex regex = new Regex("[^0-9.]+");
            e.Handled = regex.IsMatch(e.Text) || (e.Text == "." && textBox.Text.Contains("."));
        }

        private void x_ValueBox_GotFocus(object sender, RoutedEventArgs e)
        {
            TextBox textBox = sender as TextBox;
            if (textBox != null)
            {
                LastText = textBox.Text;
                textBox.SelectionStart = textBox.Text.Length;
            }
        }


        private void x_ValueBox_LostFocus(object sender, RoutedEventArgs e)
        {
            TextBox textBox = (TextBox)sender;
            if (textBox.Text == "")
            {
                textBox.Text = LastText;
            }
            if (double.TryParse(textBox.Text, out double value))
            {
                if (value > MaxValue)
                {
                    DefaultValue = MaxValue;
                    textBox.Text = MaxValue.ToString();
                }
                else if (value < MinValue)
                {
                    DefaultValue = MinValue;
                    textBox.Text = MinValue.ToString();
                }
                else
                    DefaultValue = value;
            }
            ValueChanged?.Invoke(this, x_ChildHeader.Content?.ToString());
        }

        private void x_ValueBox_MouseLeave(object sender, MouseEventArgs e)
        {
            TextBox textBox = (TextBox)sender;
            if (textBox.Text == "")
            {
                textBox.Text = LastText;
            }
            if (double.TryParse(textBox.Text, out double value))
            {
                if (value > MaxValue)
                {
                    textBox.Text = MaxValue.ToString();
                }
                else if (value < MinValue)
                {
                    textBox.Text = MinValue.ToString();
                }
            }

            Keyboard.ClearFocus();
        }

        private void x_ValueBox_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                TextBox textBox = (TextBox)sender;
                if (textBox.Text == "")
                {
                    textBox.Text = LastText;
                }
                if (double.TryParse(textBox.Text, out double value))
                {

                    if (value > MaxValue)
                    {
                        DefaultValue = MaxValue;
                        textBox.Text = MaxValue.ToString();
                    }
                    else if (value < MinValue)
                    {
                        DefaultValue = MinValue;
                        textBox.Text = MinValue.ToString();
                    }
                    else
                        DefaultValue = value;
                }
                ValueChanged?.Invoke(this, x_ChildHeader.Content?.ToString());
            }
        }
        #endregion
    }
}