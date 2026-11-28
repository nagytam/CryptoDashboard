Feature: Trade simulator
  The simulator backtests a strategy on the stored prices, and says clearly that it is not advice.

  Scenario: The simulator states that it is a historical simulation only
    Given I open the page "simulator"
    Then I see the page heading "Trade simulator"
    And I see the text "This is a historical simulation only and not financial advice."
