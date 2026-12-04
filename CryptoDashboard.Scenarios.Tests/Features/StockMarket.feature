Feature: Stock market
  The stock market page lists the largest US-listed companies by market capitalization, and shows the chart
  and the financial data of the company the visitor chooses.

  Scenario: The stock market page lists the largest companies with their figures
    Given I open the page "stocks"
    Then I see the page heading "Stock market"
    And I see the column header "Market cap"
    And I see the text "Valuation"
    And I see the text "Financials"

  Scenario: The settings show the stock market data source
    Given I open the page "settings"
    When I open the tab "Data sources"
    Then I see the text "Stock market data source"
