Feature: Personal holdings and price alerts
  The holdings and the alerts are kept in this browser. They are never sent to the server.

  Scenario: A holding is added and valued at the price on a past date
    Given I open the page "portfolio"
    Then I see the page heading "Portfolio"
    When I choose "Bitcoin (BTC)" in the list labelled "Coin"
    And I enter "2" in the field labelled "Amount"
    And I click the button "Add holding"
    Then I see the table row "BTC"
    When I choose "Prices on a date" in the list labelled "Valuation"
    And I enter "2024-01-15" in the field labelled "Date"
    Then I see the text "Prices on 2024-01-15"

  Scenario: A known stock from the data feed is added and priced from the feed
    Given I open the page "portfolio"
    When I choose "Stock" in the list with id "holding-kind"
    And I choose "Known stock, priced from the data feed" in the list with id "holding-source"
    And I choose "Apple Inc. (AAPL)" in the list with id "holding-stock"
    And I enter "2" in the field labelled "Amount"
    And I click the button "Add holding"
    Then I see the table row "AAPL"

  Scenario: A stock is saved with its cost price, currency, ISIN and stock exchange
    Given I open the page "portfolio"
    When I choose "Stock" in the list with id "holding-kind"
    And I choose "Known stock, priced from the data feed" in the list with id "holding-source"
    And I choose "Apple Inc. (AAPL)" in the list with id "holding-stock"
    And I enter "2" in the field labelled "Amount"
    And I enter "150" in the field with id "holding-cost"
    And I choose "EUR" in the list with id "holding-currency"
    And I enter "US0378331005" in the field with id "holding-isin"
    And I enter "NASDAQ" in the field with id "holding-exchange"
    And I click the button "Add holding"
    Then I see the table row "AAPL"
    And I see the text "US0378331005 · NASDAQ"

  Scenario: A custom fund is added with a price typed in by hand
    Given I open the page "portfolio"
    When I choose "Fund" in the list with id "holding-kind"
    And I enter "Index fund" in the field with id "holding-name"
    And I enter "10" in the field with id "holding-manual-price"
    And I enter "3" in the field labelled "Amount"
    And I click the button "Add holding"
    Then I see the table row "Index fund"
    And I see the text "Entered price"

  Scenario: Holdings are imported from an XML file
    Given I open the page "portfolio"
    When I import the holdings file:
      """
      <holdings version="1">
        <holding symbol="ETHUSDT" amount="3" purchaseDate="2024-02-01" purchasePrice="2500"/>
        <holding symbol="NOTACOIN" amount="1"/>
      </holdings>
      """
    Then I see the text "Imported 1 holding, 0 already held and skipped, 1 rejected."
    And I see the table row "ETH"

  Scenario: The currency chosen on the converter is the currency the portfolio shows
    Given I open the page "currency"
    When I choose "EUR" in the list labelled "To"
    And I go to the page "portfolio"
    And I choose "Bitcoin (BTC)" in the list labelled "Coin"
    And I enter "2" in the field labelled "Amount"
    And I click the button "Add holding"
    Then I see the column header "Value in EUR"

  Scenario: A price alert is set on a coin
    Given I open the page "alerts"
    Then I see the page heading "Price alerts"
    When I choose "Ethereum (ETH)" in the list with id "alert-coin"
    And I enter "1000000" in the field with id "alert-level"
    And I click the button "Add alert"
    Then I see the text "Waiting for the price"
