# Game Library and Player Stats Manager

**Student:** Alisha Chaudhary

**Module:** CET2007

**Scenario:** 1, Game Library and Player Stats Manager

## About
A C# (.NET 8) console program for a small indie game studio. It keeps
track of players, games, hours played and high scores. Data is saved to
files, so nothing is lost when the program closes.

## Features
- Add, view, update and delete players (Standard or Premium)
- Add, view, update and delete games
- Record play sessions and correct statistics
- See the best score for each of the last 5 days played
- Search players by ID (binary search) or username (linear search)
- Sort players by username, hours, score or ID
- Compare Bubble sort with the built-in sort
- Show the most active players and top scores
- Export the report to a TXT file
- Badges: Rookie, Silver, Gold and Elite

## Requirements
- Visual Studio 2026
- .NET 8

## How to run
1. Download or clone this repository.
2. Open 'GameStatsManager.sln' in Visual Studio.
3. Set 'GameStatsManager' as the startup project.
4. Click the green Start button.

## How to use
1. Add a game (option 5).
2. Add a player (option 1).
3. Record a play session (option 9).
4. Search, sort or view reports (options 11 to 17).
5. Enter 0 to exit. Type 'cancel' at a prompt to go back.

## How to run the tests
Choose Test, then Run All Tests. There are 208 tests.

## Data files
These are created in a 'Data' folder beside the program.
- 'players.json' - players and their statistics
- 'games.json' - the game library
- 'activity.txt' - log of actions, warnings and errors

## Project structure
- 'Models' - players, games and records
- 'Services' - program rules and reports
- 'Persistence' - JSON saving and loading
- 'Algorithms' - searching and sorting
- 'Factories' - creates players
- 'Interfaces' - storage, sorting and logging
- 'Logging' - writes the log file
- 'UI' - menu and input checks
- 'Exceptions' - custom errors
- 'GameStatsManager.Tests' - xUnit tests

## Design choices
- **OOP:** Standard and Premium players inherit from 'Player'. Premium
  also shows average play time per game.
- **Repository:** keeps file code separate from program rules.
- **Strategy:** lets the sorting method be changed.
- **Factory:** creates the correct type of player in one place.
- **Singleton:** one logger writes to the log file.
- **Error handling:** wrong input is asked for again, and damaged data
  files are backed up.
