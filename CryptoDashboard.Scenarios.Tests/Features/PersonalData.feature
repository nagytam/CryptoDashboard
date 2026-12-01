Feature: Personal holdings, watchlist and price alerts
  The holdings, the watchlist and the alerts are kept in this browser. They are never sent to the server.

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
    And I click "Portfolio" in the main menu
    And I choose "Bitcoin (BTC)" in the list labelled "Coin"
    And I enter "2" in the field labelled "Amount"
    And I click the button "Add holding"
    Then I see the column header "Value in EUR"

  Scenario: A coin is put on the watchlist and a price alert is set on it
    Given I open the page "watchlist"
    Then I see the page heading "Watchlist"
    When I choose "Ethereum (ETH)" in the list with id "watch-coin"
    And I click the button "Add to watchlist"
    Then I see the table row "ETH"
    When I choose "Ethereum (ETH)" in the list with id "alert-coin"
    And I enter "1000000" in the field with id "alert-level"
    And I click the button "Add alert"
    Then I see the text "Waiting for the price"
