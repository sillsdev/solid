// Copyright (c) 2007-2014 SIL International
// Licensed under the MIT license: opensource.org/licenses/MIT

using System;
using System.Windows.Forms;

namespace SolidGui.Filter
{
    /// <summary>
    /// The filter chooser is the list of filters the user can click on.
    /// This class is the View (ui-specific) half of this control
    /// </summary>
    public partial class FilterChooserView : UserControl
    {
        private FilterChooserPM _model; // /
        private bool _changingFilter = false;

        //??? Would be nice if we didn't need to expose this. CJP
        public FilterChooserPM Model
        {
            get { return _model; }
        }

        public FilterChooserView()
        {
            InitializeComponent();
        }

        public void BindModel(FilterChooserPM model)
        {
            // cut any old wires first
            if (_model != null)
            {
                _model.WarningFilterChanged -= OnWarningFilterChanged;
                
            }
            // wire it up
            _model = model;
            _model.WarningFilterChanged += OnWarningFilterChanged;
        }

        private void FilterChooserView_Load(object sender, EventArgs e)
        {
            UpdateDisplay();            
        }

        //when someone changes the filter in our PM
        public void OnWarningFilterChanged(object sender, RecordFilterChangedEventArgs e)
        {

            _changingFilter = true; // prevents event-firing loops -JMC

            // Remove the selection (start with blank slate)
            _warningFilterListBox.SelectedIndex = -1;

            // Find the new filter in our list and select it
            if (e.RecordFilter != null)
            {
                _warningFilterListBox.SelectedIndex = _warningFilterListBox.Items.IndexOf(e.RecordFilter);
            }

/*
            foreach (RecordFilter filter in _warningFilterListBox.Items)
            {
                if (filter == e.RecordFilter)
                {
                    _warningFilterListBox.SelectedIndex = _warningFilterListBox.Items.IndexOf(filter);
                    break;
                }
            }
*/

            _changingFilter = false; 
        }

        private void _filterList_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (!_changingFilter)
            {
                ListBox.SelectedObjectCollection sel = _warningFilterListBox.SelectedItems;
                if (sel != null && sel.Count > 0)
                {
                    var filter = (RecordFilter)_warningFilterListBox.SelectedItem;
                    TimingLog.StartUserAction("click error filter \"" + filter.Name + "\" (" + filter.Count + " records)");
                    _model.ActiveWarningFilter = filter;
                }
            }
        }

        public void UpdateDisplay()
        {
            if (DesignMode)
            {
                return;
            }

            _warningFilterListBox.Items.Clear();

            if (_model == null) return;
            if (_model.RecordFilters == null) return;
            foreach (RecordFilter filter in _model.RecordFilters)
            {
                _warningFilterListBox.Items.Add(filter);
            }
        }
    }
}
