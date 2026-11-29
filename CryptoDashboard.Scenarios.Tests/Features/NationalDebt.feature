Feature: National debt
  The national debt page charts the total public debt, and the money supply with a selected coin price.

  Scenario: The national debt page shows the money supply and coin price chart
    Given I open the page "national-debt"
    Then I see the page heading "National debt"
    And I see the text "Money supply and coin price over time"
    And I see the text "M2 money stock"
