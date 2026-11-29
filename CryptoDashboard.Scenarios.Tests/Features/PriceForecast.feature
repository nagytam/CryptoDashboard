Feature: Price forecast
  The forecast page predicts the daily close of a coin with ML.NET, and says clearly that it is only an estimate.

  Scenario: The forecast shows the expected close and a day-by-day table
    Given I open the page "forecast"
    Then I see the page heading "Price forecast"
    And the forecast table has 30 days
    And I see the text "Read this as a statistical estimate, not a prediction."

  Scenario: The horizon can be changed
    Given I open the page "forecast"
    When I choose the forecast horizon "7 days"
    Then the forecast table has 7 days
    When I choose the forecast horizon "90 days"
    Then the forecast table has 90 days
