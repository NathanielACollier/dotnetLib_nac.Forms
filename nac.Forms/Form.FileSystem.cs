using System;
using System.Linq;
using System.Threading.Tasks;

namespace nac.Forms
{
    public partial class Form
    {
        public class FilePathFor_Functions
        {
            public Action<string> updateFileName { get; set; }
        }
        
        public Form FilePathFor(string fieldName, 
            string fileFilter = null,
            string initialFileName = null,
            bool fileMustExist = true,
            Func<string, Task> onFilePathChanged = null,
            FilePathFor_Functions functions = null,
            model.Style style = null
        )
        {
            setModelIfNull(fieldName, "");

            var filePicker = new controls.FilePicker();

            lib.styleUtil.style(this, filePicker, style);

            filePicker.FileMustExist = fileMustExist;
            filePicker.FileFilter = fileFilter;
            filePicker.InitialFileName = initialFileName;
            
            AddBinding<string>(fieldName, filePicker, controls.FilePicker.FilePathProperty, true);

            filePicker.FilePathChanged += async (_s, _args) =>
            {
                if (onFilePathChanged != null)
                {
                    await onFilePathChanged(_args);
                }
            };
            
            this.AddRowToHost(filePicker);
            return this;
        }



        public Form DirectoryPathFor(string fieldName,
            Func<string, Task> onDirectoryPathChanged = null,
            model.Style style = null)
        {
            setModelIfNull(fieldName, ""); // make sure the model has a value for this to start out

            var directoryPicker = new controls.DirectoryPicker();

            lib.styleUtil.style(this, directoryPicker, style);
            
            AddBinding<string>(fieldName, directoryPicker, controls.DirectoryPicker.DirectoryPathProperty, true);

            directoryPicker.DirectoryPathChanged += async (_s, _args) =>
            {
                if (onDirectoryPathChanged != null)
                {
                    await onDirectoryPathChanged(_args);
                }
            };
            
            this.AddRowToHost(directoryPicker);
            return this;
        }




        public async Task<string> ShowOpenFolderDialog()
        {
            /* examples of using newer storage API is here: https://docs.avaloniaui.net/docs/basics/user-interface/file-dialogs
             */
            var storageProvider = this.win.StorageProvider;

            var folders = await storageProvider.OpenFolderPickerAsync(new Avalonia.Platform.Storage.FolderPickerOpenOptions
            {
                AllowMultiple = false
            });

            if (!folders.Any())
            {
                return "";
            }

            return folders.First().Path.LocalPath;
        }


        public async Task<string> ShowOpenFileDialog(string title = null,
            string pattern = null,
            string initialDirectory = null)
        {
            /*
             * Opens a file picker and returns the chosen file's local path
             * ("" when cancelled -- same convention as ShowOpenFolderDialog).
             * pattern is a simple glob such as "*.xml" or "*.ffs_db".
             */
            var storageProvider = this.win.StorageProvider;

            var options = new Avalonia.Platform.Storage.FilePickerOpenOptions
            {
                Title = title,
                AllowMultiple = false,
            };

            if (!string.IsNullOrWhiteSpace(pattern))
            {
                options.FileTypeFilter = new[]
                {
                    new Avalonia.Platform.Storage.FilePickerFileType("Files")
                    {
                        Patterns = new[] { pattern },
                    },
                };
            }

            if (!string.IsNullOrWhiteSpace(initialDirectory))
            {
                try
                {
                    var startFolder = await storageProvider.TryGetFolderFromPathAsync(new Uri(initialDirectory));

                    if (startFolder != null)
                    {
                        options.SuggestedStartLocation = startFolder;
                    }
                }
                catch (UriFormatException)
                {
                    // not a well-formed path -- the dialog simply opens without a start location
                }
            }

            var files = await storageProvider.OpenFilePickerAsync(options);

            if (!files.Any())
            {
                return "";
            }

            return files.First().Path.LocalPath;
        }


        public async Task<string> ShowSaveFileDialog(string title = null,
            string pattern = null,
            string initialFileName = null)
        {
            /*
             * Saves a file via the picker and returns the chosen file's local
             * path ("" when cancelled -- same convention as ShowOpenFolderDialog).
             * pattern is a simple glob such as "*.xml".
             */
            var storageProvider = this.win.StorageProvider;

            var options = new Avalonia.Platform.Storage.FilePickerSaveOptions
            {
                Title = title,
                ShowOverwritePrompt = true,
            };

            if (!string.IsNullOrWhiteSpace(initialFileName))
            {
                options.SuggestedFileName = initialFileName;
            }

            if (!string.IsNullOrWhiteSpace(pattern))
            {
                var fileType = new Avalonia.Platform.Storage.FilePickerFileType("Files")
                {
                    Patterns = new[] { pattern },
                };

                options.FileTypeChoices = new[] { fileType };
                options.SuggestedFileType = fileType;

                // "*.xml" -> "xml" so the platform can append the extension
                var extension = pattern.TrimStart('*').TrimStart('.');

                if (!string.IsNullOrEmpty(extension))
                {
                    options.DefaultExtension = extension;
                }
            }

            var saved = await storageProvider.SaveFilePickerAsync(options);

            if (saved == null)
            {
                return "";
            }

            return saved.Path.LocalPath;
        }
        
        
        
        
        
    }
}