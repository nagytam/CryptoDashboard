Feature: Trade simulator
  The simulator backtests a strategy on the stored prices, and says clearly that it is not advice.

  Scenario: The simulator states that it is a historical simulation only
    Given I open the page "simulator"
    Then I see the page heading "Trade simulator"
    And I see the text "This is a historical simulation only and not financial advice."

  Scenario: Strategies are compared on one chart and their signals are shown separately
    Given I open the page "simulator"
    Then I see the section "Compare strategies"
    And the comparison chart is drawn
    And the box "Plot SMA crossover on the chart" is checked
    And the box "Show SMA crossover buy and sell signals" is not checked
    When I check the box "Show SMA crossover buy and sell signals"
    Then the box "Show SMA crossover buy and sell signals" is checked
    When I uncheck the box "Plot SMA crossover on the chart"
    Then the box "Plot SMA crossover on the chart" is not checked
    And the comparison chart is drawn
