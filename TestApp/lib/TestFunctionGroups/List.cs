using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using nac.Forms;
using nac.Forms.lib;
using nac.Forms.model;
using TestApp.model;


namespace TestApp.lib.TestFunctionGroups;

public class List
{
    private static nac.Logging.Logger log = new();
    
    public static void ButtonCounter(Form child)
    {   
        var items = new System.Collections.ObjectModel.ObservableCollection<TestList_ButtonCounterExample_ItemModel>();

        // display 5 counters
        for( int i = 0; i < 10; ++i){
            items.Add(new TestList_ButtonCounterExample_ItemModel{
                Counter = 0,
                Label = $"Counter {i}"
            });
        }

        child.Model["items"] = items;
        child.List<TestList_ButtonCounterExample_ItemModel>("items", row=>{
                
            row.HorizontalGroup(hg=>{
                hg.TextFor("Label")
                    .Button("Next", async ()=>{
                        var model = row.Model[SpecialModelKeys.DataContext] as TestList_ButtonCounterExample_ItemModel;
                        ++model.Counter;
                    })
                    .Text("Counter is: ")
                    .TextFor("Counter");
            });
        });
    }
    
    
    
    public static void ItemsControlSimple(Form child)
    {
        var items = new System.Collections.ObjectModel.ObservableCollection<nac.utilities.BindableDynamicDictionary>();
        child.Model["items"]  = items;
        var newItem = new nac.utilities.BindableDynamicDictionary();
        newItem["Prop1"] = "fish";
            
        items.Add(newItem);
        newItem = new nac.utilities.BindableDynamicDictionary();
        newItem["Prop1"] = "Blanket";
        items.Add(newItem);

        child.Text("Simple List")
            .List<nac.utilities.BindableDynamicDictionary>("items", (itemForm) =>
            {
                itemForm.TextFor("Prop1");
            }, style: new Style()
            {
                height = 500,
                width = 300,
                backgroundColor = Avalonia.Media.Colors.Aquamarine
            }, onSelectionChanged: (_selectedEntries) =>
            {
                log.Info($"New items selected: {string.Join(",", _selectedEntries.Select(m=>m["Prop1"] as string))}");
            })
            .HorizontalGroup((hgChild) =>
            {
                // default some stuff
                child.Model["NewItem"] = nac.utilities.BindableDynamicDictionary.From(new
                {
                    Prop1 = "Frog Prince"
                });

                hgChild.Text("Prop1: ")
                    .TextBoxFor("NewItem.Prop1")
                    .Button("Add Item", async () =>
                    {
                        newItem = new nac.utilities.BindableDynamicDictionary();
                        newItem["Prop1"] = child.Model.GetAsDict("NewItem")["Prop1"] as string;
                        items.Add(newItem);
                    });
            });

        nac.Forms.UITesterApp.repos.UIElementsUtility.logViewer(child, "logEntriesList");
        log.Info("App Ready to go");
    }
    
    
    
    
    public static void JustStrings(Form f)
    {
        var items = new ObservableCollection<string>();
        new[] {"Walnut", "Peanut", "Cashew"}.ToList().ForEach(x=> items.Add(x));
        f.Model["myList"] = items;

        f.Text("This is a list of strings")
            .List<string>(itemSourcePropertyName: "myList",
                onSelectionChanged: (selectedItems) =>
                {
                    log.Info("You selected: " + string.Join(";", selectedItems));
                });

        nac.Forms.UITesterApp.repos.UIElementsUtility.logViewer(f, "logEntriesList");
    }


    public static void JustStrings_TemplateTextBox(Form f)
    {
        var items = new ObservableCollection<model.BindableString>();
        new[] {"Walnut", "Peanut", "Cashew"}.ToList().ForEach(x=> items.Add(new model.BindableString(x)));
        f.Model["myList"] = items;

        f.Text("This is a list of strings")
            .List<model.BindableString>(itemSourcePropertyName: "myList",
                populateItemRow: row =>
                {
                    row.TextBoxFor(modelFieldName: nameof(model.BindableString.Value));
                },
                onSelectionChanged: (selectedItems) =>
                {
                    log.Info("You selected: " + string.Join(";", selectedItems));
                });
    }
    
    
    
    public static void ModifyUIInThread(Form f)
    {
        var list = new ObservableCollection<model.TestList_ButtonCounterExample_ItemModel>();

        f.Model["entries"] = list;

        f.HorizontalGroup(h =>
        {
            h.Text("My List")
                .Button("Add", async () =>
                {
                    Task.Run(() =>
                    {
                        Thread.Sleep(200); // cause a delay
                        f.InvokeAsync(async () =>
                        {
                            list.Add(new model.TestList_ButtonCounterExample_ItemModel()
                            {
                                Label = Guid.NewGuid().ToString("N")
                            });
                        });
                    });
                });
        }).List<model.TestList_ButtonCounterExample_ItemModel>(itemSourcePropertyName: "entries",
            populateItemRow: myRow =>
            {
                myRow.HorizontalStack(h =>
                {
                    h.Text("Label: ")
                        .TextBoxFor("Label");
                });
            });
    }



    private static void WrapPanel(Form f)
    {
        var items = new ObservableCollection<nac.utilities.BindableDynamicDictionary>
        {
            nac.utilities.BindableDynamicDictionary.From(new
            {
                Text = "Alpha"
            }),
            nac.utilities.BindableDynamicDictionary.From(new
            {
                Text = "Bravo"
            }),
            nac.utilities.BindableDynamicDictionary.From(new
            {
                Text = "Charlie"
            }),
            nac.utilities.BindableDynamicDictionary.From(new
            {
                Text = "Delta"
            })
        };
        f.Model["items"] = items;

        f.HorizontalGroup(hg =>
        {
            hg.Text("You choose: ", style: "color:red;")
                .TextBoxFor("current");
        }).List<nac.utilities.BindableDynamicDictionary>("items", row =>
        {
            row.Button(btn => btn.TextFor("Text"), onClick: async () =>
            {
                f.Model["current"] = (row.DataContext as nac.utilities.BindableDynamicDictionary)["Text"];
            });
        }, wrapContent: true);
    }


    /*
     Verifies the List onVisibleItemsChanged parameter: as the user scrolls the
     list, the callback reports the data indices of the items currently realized
     and visible. The count and first/last indices are shown below the list and
     update as you scroll (or resize the window smaller to see the count drop).
     */
    public static void VisibleItemsCallback(Form f)
    {
        var items = new ObservableCollection<TestList_ButtonCounterExample_ItemModel>();
        for (int i = 0; i < 50; ++i)
        {
            items.Add(new TestList_ButtonCounterExample_ItemModel
            {
                Counter = i,
                Label = $"Item {i}",
            });
        }

        f.Model["items"] = items;
        f.Model["visibleCount"] = 0;
        f.Model["visibleRange"] = "";

        f.Text("Scroll this list (or shrink the window) and watch the count below")
            .List<TestList_ButtonCounterExample_ItemModel>("items",
                row =>
                {
                    row.TextFor("Label");
                },
                onVisibleItemsChanged: (visibleIndices) =>
                {
                    f.Model["visibleCount"] = visibleIndices.Count;

                    if (visibleIndices.Count > 0)
                    {
                        int first = visibleIndices.Min();
                        int last = visibleIndices.Max();
                        f.Model["visibleRange"] = $"first: {first}, last: {last}";
                    }
                    else
                    {
                        f.Model["visibleRange"] = "";
                    }
                });

        f.Text("Visible item count: ")
            .TextFor("visibleCount");

        f.TextFor("visibleRange");
    }
    
    
}