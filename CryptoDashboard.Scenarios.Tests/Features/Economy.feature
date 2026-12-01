Feature: Economy
  The economy page charts the US money supply, the national debt and inflation together, and the visitor chooses which of them to show.

  Scenario: The economy page shows the selectable series on one chart
    Given I open the page "economy"
    Then I see the page heading "Economy"
    And I see the text "Economic series over time"
    And I see the text "US inflation (year over year)"
    And I see the text "Coin price"
