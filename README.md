# API Regression Testing Tool

A testing tool designed to perform **automated regression testing for an ASP.NET Core Ecommerce API**.
This project validates core API functionalities such as **product CRUD operations**, ensuring the backend behaves correctly after code changes.

The tool uses **xUnit integration tests**, **WebApplicationFactory**, and automated scripts to run tests and generate reports.

---

## Features

* Automated **API regression testing**
* Integration testing for ASP.NET Core APIs
* Product CRUD API validation
* Automated test execution with PowerShell
* Code coverage report generation
* HTML test coverage reports
* Structured test configuration

---

## Tech Stack

* **C#**
* **.NET / ASP.NET Core**
* **xUnit**
* **WebApplicationFactory**
* **PowerShell**
* **TRX test reports**
* **Code coverage tools**

---

## Project Structure

```
TEST
│
├── backend/EcommerceApi
│   ├── Program.cs
│   ├── appsettings.json
│   ├── appsettings.Development.json
│
├── test_tool
│   ├── ApiRegression.Tests
│   │   ├── ProductCrudTests.cs
│   │   ├── TestAppFactory.cs
│   │   ├── TestConfig.cs
│   │
│   ├── TestResults
│   ├── coverage-html
│
├── ApiRegressionTool.slnx
├── run_regression.ps1
```

---

## Test Cases

Example test cases implemented:

* Create Product
* Get Product
* Update Product
* Delete Product
* Validate API responses
* Verify database interactions

---

## Running Tests

### Run tests manually

```bash
dotnet test
```

---

## Automated Regression Execution

You can run the regression testing script:

```powershell
./run_regression.ps1
```

This script will:

* Execute integration tests
* Generate TRX test results
* Produce code coverage reports
* Output HTML coverage reports

---

## Test Reports

After execution, reports will be generated in:

```
test_tool/ApiRegression.Tests/TestResults
test_tool/coverage-html
```

You can open the HTML report in a browser to analyze test coverage.

---

## Author

This is a personal project created to practice automated API testing and regression testing with .NET.
