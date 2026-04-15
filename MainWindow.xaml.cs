/* Module: Advanced Programming Practical Assesment 1 
 * Name: Ryan Daly
 * Student Number: S00237889
 * Date: 15/04/2026
 */
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Threading;


namespace LibraryBookTracker
{
    public partial class MainWindow : Window
    {
        // colections
        private readonly List<Book> books = new List<Book>();
        private readonly Queue<int> searchYears = new Queue<int>();

        // monitor lock 
        private readonly object booksLock = new object();
        private readonly object searchLock = new object();

        // threads
        private Thread bookThread;
        private Thread searchThread;

       
        private readonly BackgroundWorker reportWorker = new BackgroundWorker();

        private bool appRunning = true;

        public MainWindow()
        {
            InitializeComponent();

            SetupBackgroundWorker();
            StartThreads();
        }

        private void SetupBackgroundWorker()
        {
            reportWorker.WorkerReportsProgress = true;
            reportWorker.WorkerSupportsCancellation = true;

            reportWorker.DoWork += ReportWorker_DoWork;
            reportWorker.ProgressChanged += ReportWorker_ProgressChanged;
            reportWorker.RunWorkerCompleted += ReportWorker_RunWorkerCompleted;
        }

        private void StartThreads()
        {
            // Thread 1: Book record thread
            bookThread = new Thread(BookRecordThreadMethod);
            bookThread.Name = "Book Record Thread";
            bookThread.IsBackground = true;

            // Thread 2: Search criteria thread
            searchThread = new Thread(SearchCriteriaThreadMethod);
            searchThread.Name = "Search Criteria Thread";
            searchThread.IsBackground = true;

            bookThread.Start();
            searchThread.Start();

            // Thread 3: Reporting BackgroundWorker
            if (!reportWorker.IsBusy)
            {
                reportWorker.RunWorkerAsync();
            }
        }    
        // Thread 1: Book Record
        
        private void BookRecordThreadMethod()
        {
            while (appRunning)
            {
                for (int seconds = 10; seconds >= 1; seconds--)
                {
                    Dispatcher.Invoke(() =>
                    {
                        txtBookCountdown.Text = $"Next save in: {seconds}s";
                    });

                    Thread.Sleep(1000);
                }

                string title = "";
                string author = "";
                string yearText = "";
                
                Dispatcher.Invoke(() =>
                {
                    title = txtTitle.Text.Trim();
                    author = txtAuthor.Text.Trim();
                    yearText = txtPublicationYear.Text.Trim();
                });

                if (!string.IsNullOrWhiteSpace(title) &&
                    !string.IsNullOrWhiteSpace(author) &&
                    int.TryParse(yearText, out int year))
                {
                    Book newBook = new Book(title, author, year);

                    Monitor.Enter(booksLock);
                    try
                    {
                        books.Add(newBook);
                    }
                    finally
                    {
                        Monitor.Exit(booksLock);
                    }

                    Dispatcher.Invoke(() =>
                    {
                        txtTitle.Clear();
                        txtAuthor.Clear();
                        txtPublicationYear.Clear();
                        txtBookThreadStatus.Text = $"Saved book: {newBook.Title} ({newBook.PublicationYear})";
                        txtGeneralStatus.Text = $"Book added by {Thread.CurrentThread.Name}";
                    });
                }
                else
                {
                    Dispatcher.Invoke(() =>
                    {
                        txtBookThreadStatus.Text = "Waiting for complete book input...";
                    });
                }
            }
        }   
        
        // Thread 2: Search Criteria      
        private void SearchCriteriaThreadMethod()
        {
            while (appRunning)
            {
                string searchText = "";

                Dispatcher.Invoke(() =>
                {
                    searchText = txtSearchYear.Text.Trim();
                });

                if (int.TryParse(searchText, out int searchYear))
                {
                    for (int seconds = 15; seconds >= 1; seconds--)
                    {
                        Dispatcher.Invoke(() =>
                        {
                            txtSearchCountdown.Text = $"Next check in: {seconds}s";
                        });

                        Thread.Sleep(1000);
                    }

                    Monitor.Enter(searchLock);
                    try
                    {
                        searchYears.Enqueue(searchYear);
                    }
                    finally
                    {
                        Monitor.Exit(searchLock);
                    }

                    Dispatcher.Invoke(() =>
                    {
                        txtSearchYear.Clear();
                        txtSearchThreadStatus.Text = $"Queued search year: {searchYear}";
                        txtGeneralStatus.Text = $"Search year added by {Thread.CurrentThread.Name}";
                    });
                }
                else
                {
                    for (int seconds = 15; seconds >= 1; seconds--)
                    {
                        Dispatcher.Invoke(() =>
                        {
                            txtSearchCountdown.Text = $"Next check in: {seconds}s";
                            txtSearchThreadStatus.Text = "Waiting for valid search input...";
                        });

                        Thread.Sleep(1000);
                    }
                }
            }
        }    
        
        // Thread 3: Reporting BackgroundWorker      
        private void ReportWorker_DoWork(object sender, DoWorkEventArgs e)
        {
            BackgroundWorker worker = sender as BackgroundWorker;

            while (appRunning)
            {
                int? yearToSearch = null;

                // check to see search year exists
                Monitor.Enter(searchLock);
                try
                {
                    if (searchYears.Count > 0)
                    {
                        yearToSearch = searchYears.Dequeue();
                    }
                }
                finally
                {
                    Monitor.Exit(searchLock);
                }

                if (yearToSearch.HasValue)
                {
                    List<string> matchingTitles = new List<string>();
                    //search books
                    Monitor.Enter(booksLock);
                    try
                    {
                        foreach (Book book in books)
                        {
                            if (book.PublicationYear == yearToSearch.Value)
                            {
                                matchingTitles.Add(book.Title);
                            }
                        }
                    }
                    finally
                    {
                        Monitor.Exit(booksLock);
                    }
                    worker.ReportProgress(0, new SearchProgressData
                    {
                        ClearResults = true,
                        Message = $"Searching for books from year {yearToSearch.Value}..."
                    });

                    if (matchingTitles.Count == 0)
                    {
                        Thread.Sleep(500);

                        worker.ReportProgress(100, new SearchProgressData
                        {
                            TitleToAdd = $"No books found for year {yearToSearch.Value}",
                            Message = $"Search complete for {yearToSearch.Value}"
                        });

                        Thread.Sleep(2000);

                        worker.ReportProgress(0, new SearchProgressData
                        {
                            ResetProgressBar = true
                        });

                        continue;
                    }

                    for (int i = 0; i < matchingTitles.Count; i++)
                    {
                        if (worker.CancellationPending)
                        {
                            e.Cancel = true;
                            return;
                        }

                        int percentage = ((i + 1) * 100) / matchingTitles.Count;

                        worker.ReportProgress(percentage, new SearchProgressData
                        {
                            TitleToAdd = matchingTitles[i],
                            Message = $"Displaying results for {yearToSearch.Value}..."
                        });

                        Thread.Sleep(1000);
                    }

                    Thread.Sleep(2000);

                    worker.ReportProgress(0, new SearchProgressData
                    {
                        ResetProgressBar = true,
                        Message = $"Finished search for year {yearToSearch.Value}"
                    });
                }
                else
                {
                    Thread.Sleep(500);
                }
            }
        }
        private void ReportWorker_ProgressChanged(object sender, ProgressChangedEventArgs e)
        {
            progressBarSearch.Value = e.ProgressPercentage;

            if (e.UserState is SearchProgressData data)
            {
                if (data.ClearResults)
                {
                    lstResults.Items.Clear();
                }

                if (!string.IsNullOrWhiteSpace(data.TitleToAdd))
                {
                    lstResults.Items.Add(data.TitleToAdd);
                }

                if (!string.IsNullOrWhiteSpace(data.Message))
                {
                    txtGeneralStatus.Text = data.Message;
                }

                if (data.ResetProgressBar)
                {
                    progressBarSearch.Value = 0;
                }
            }
        }

        private void ReportWorker_RunWorkerCompleted(object sender, RunWorkerCompletedEventArgs e)
        {
            if (e.Cancelled)
            {
                txtGeneralStatus.Text = "Reporting worker cancelled.";
            }
            else if (e.Error != null)
            {
                txtGeneralStatus.Text = $"Reporting worker error: {e.Error.Message}";
            }
            else
            {
                txtGeneralStatus.Text = "Reporting worker completed.";
            }
        }
        protected override void OnClosing(CancelEventArgs e)
        {
            appRunning = false;

            if (reportWorker.IsBusy)
            {
                reportWorker.CancelAsync();
            }

            base.OnClosing(e);
        }
    }

    public class SearchProgressData
    {
        public bool ClearResults { get; set; }
        public bool ResetProgressBar { get; set; }
        public string TitleToAdd { get; set; }
        public string Message { get; set; }
    }
}