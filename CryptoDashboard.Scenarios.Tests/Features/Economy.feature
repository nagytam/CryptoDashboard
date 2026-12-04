Feature: Economy
  The economy page charts the US money supply, the national debt, inflation and the US Treasury yields together, and the visitor chooses which of them to show. It also lists the central bank rate decisions.

  Scenario: The economy page shows the selectable series on one chart
    Given I open the page "economy"
    Then I see the page heading "Economy"
    And I see the text "Economic series over time"
    And I see the text "US inflation (year over year)"
    And I see the text "Coin price"

  Scenario: The economy page shows the risk-free benchmark and the central bank rate decisions
    Given I open the page "economy"
    Then I see the text "US Treasury yields (risk-free rates)"
    And I see the text "Central bank rate decisions"
