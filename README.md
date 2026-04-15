# Library Book Tracker

Name: Ryan Daly   

## Overview

This is a WPF application that allows users to enter book details and search for books by publication year.  
The program demonstrates multithreading concepts including background processing and thread synchronization.

## Features

- Add books (Title, Author, Publication Year)
- Search for books by year
- Display matching results in a list
- Progress bar shows search progress
- Automatic background processing using threads

## Threading Implementation

The application uses three threads:

### 1. Book Record Thread
- Runs every 10 seconds  
- Reads input from textboxes  
- Stores valid books in a shared collection  
- Clears input fields after saving  

### 2. Search Criteria Thread
- Checks for a valid year input  
- Adds the year to a shared search list  
- Runs every 5–15 seconds depending on input  

### 3. Reporting Thread (BackgroundWorker)
- Monitors search requests  
- Finds matching books  
- Updates the ListBox and ProgressBar  
- Displays results with a delay for visibility  

## Synchronization

- Monitor is used to safely access shared collections  
- Prevents multiple threads from modifying data at the same time  

## Technologies Used

- C#
- WPF (.NET)
- BackgroundWorker
- Threading (Thread, Monitor)

## How to Run

1. Open the solution in Visual Studio  
2. Build the project  
3. Run the application  
