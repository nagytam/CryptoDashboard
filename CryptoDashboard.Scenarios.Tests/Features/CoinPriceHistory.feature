Feature: Coin price history
  Each coin has its own page with its daily price history.

  Scenario: A coin page shows the name and the daily history of the coin
    Given I open the page "coin/BTCUSDT"
    Then I see the page heading "Bitcoin"
    And I see the section "Daily history"

  Scenario: An unknown coin says that no price history is available
    Given I open the page "coin/NOSUCHCOIN"
    Then I see the page heading "Coin not found"
