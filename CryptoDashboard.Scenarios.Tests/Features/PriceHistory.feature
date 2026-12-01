Feature: Price history page
  The history page lists the daily candles of one coin, with the time of the latest update.

  Scenario: The history page shows the daily prices of the selected coin
    Given I open the page "history"
    Then I see the page heading "Price history"
    And I see the section "Bitcoin daily prices"
    And I see the text "Last price change"
